using KapSolb.Data;
using KapSolb.Models;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = "AdminCookie")]
    public class TriviaManagementController : Controller
    {
        private const int QuestionsPerPost = 5;

        private readonly ApplicationDbContext _context;

        public TriviaManagementController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ---------- LIST ----------
        // View: @model List<KapSolb.Models.TriviaQuestion>
        // show = "bank" (no date) or "scheduled" (has a date); empty = all
        [HttpGet]
        public async Task<IActionResult> Index(string? search, string? topic, DateTime? date, string? show)
        {
            var today = DateTime.Today;
            var limit = today.AddDays(31);

            var query = _context.TriviaQuestions.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(q => q.Question.Contains(s));
            }
            if (!string.IsNullOrWhiteSpace(topic))
            {
                query = query.Where(q => q.Topic == topic);
            }
            if (date.HasValue)
            {
                var day = date.Value.Date;
                var next = day.AddDays(1);
                query = query.Where(q => q.PlayDate >= day && q.PlayDate < next);
            }
            if (show == "bank")
            {
                query = query.Where(q => q.PlayDate == null);
            }
            else if (show == "scheduled")
            {
                query = query.Where(q => q.PlayDate != null);
            }

            ViewData["Search"] = search;
            ViewData["Topic"] = topic;
            ViewData["Date"] = date?.ToString("yyyy-MM-dd");
            ViewData["Show"] = show;

            ViewData["Topics"] = await _context.TriviaQuestions
                .Where(q => q.Topic != null && q.Topic != "")
                .Select(q => q.Topic!).Distinct().OrderBy(t => t).ToListAsync();

            ViewData["TodayCount"] = await _context.TriviaQuestions
                .CountAsync(q => q.PlayDate >= today && q.PlayDate < today.AddDays(1));
            ViewData["BankCount"] = await _context.TriviaQuestions.CountAsync(q => q.PlayDate == null);
            ViewData["TotalCount"] = await _context.TriviaQuestions.CountAsync();

            // "Post a topic" dropdown: topics in the question bank
            var bankTopics = await _context.TriviaQuestions
                .Where(q => q.PlayDate == null && q.Topic != null && q.Topic != "")
                .GroupBy(q => q.Topic!)
                .Select(g => new { Topic = g.Key, Count = g.Count() })
                .ToListAsync();

            ViewData["PostTopics"] = bankTopics
                .OrderBy(t => t.Topic)
                .Select(t => new TriviaTopicOption(t.Topic, t.Count))
                .ToList();

            // "Upcoming posts": the next 30 days that have questions
            var dated = await _context.TriviaQuestions
                .Where(q => q.PlayDate >= today && q.PlayDate < limit)
                .ToListAsync();

            var startedDays = (await _context.TriviaDailyAttempts
                    .Where(a => a.PlayDay >= today && a.PlayDay < limit)
                    .Select(a => a.PlayDay)
                    .Distinct()
                    .ToListAsync())
                .Select(d => d.Date)
                .ToHashSet();

            ViewData["Upcoming"] = dated
                .GroupBy(q => q.PlayDate!.Value.Date)
                .OrderBy(g => g.Key)
                .Select(g => new TriviaPostRow(
                    g.Key,
                    g.Where(q => !string.IsNullOrWhiteSpace(q.Topic))
                     .GroupBy(q => q.Topic!)
                     .OrderByDescending(x => x.Count())
                     .Select(x => x.Key)
                     .FirstOrDefault() ?? "Mixed",
                    g.Count(),
                    startedDays.Contains(g.Key)))
                .ToList();

            var questions = await query
                .OrderBy(q => q.PlayDate == null)          // scheduled first, bank last
                .ThenByDescending(q => q.PlayDate)
                .ThenBy(q => q.Topic)
                .ThenBy(q => q.QuestionId)
                .ToListAsync();

            return View(questions);
        }

        // ---------- POST A TOPIC FOR A DATE ----------
        // Picks 5 random questions of that topic from the bank and copies them onto the date.
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Post(string? topic, DateTime? date)
        {
            if (string.IsNullOrWhiteSpace(topic) || date == null)
            {
                TempData["Error"] = "Choose a topic and a date.";
                return RedirectToAction(nameof(Index));
            }

            var day = date.Value.Date;
            if (day < DateTime.Today)
            {
                TempData["Error"] = "Pick today or a future date.";
                return RedirectToAction(nameof(Index));
            }

            if (await HasStartedAsync(day))
            {
                TempData["Error"] = $"Residents already started playing on {day:MMM d, yyyy}, so that day can't be changed.";
                return RedirectToAction(nameof(Index));
            }

            var bank = await _context.TriviaQuestions
                .Where(q => q.PlayDate == null && q.Topic == topic)
                .ToListAsync();

            if (bank.Count < QuestionsPerPost)
            {
                TempData["Error"] = $"\"{topic}\" needs at least {QuestionsPerPost} questions in the question bank (it has {bank.Count}).";
                return RedirectToAction(nameof(Index));
            }

            // Replace whatever was on that day
            await ClearDayAsync(day);

            var picks = bank
                .OrderBy(_ => Random.Shared.Next())
                .Take(QuestionsPerPost)
                .ToList();

            foreach (var src in picks)
            {
                _context.TriviaQuestions.Add(TriviaSeeder.CopyForDate(src, day));
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = $"\"{topic}\" posted for {day:dddd, MMM d, yyyy}: {QuestionsPerPost} questions picked at random.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- REMOVE A POSTED DAY ----------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RemovePost(DateTime date)
        {
            var day = date.Date;

            if (await HasStartedAsync(day))
            {
                TempData["Error"] = $"Residents already started playing on {day:MMM d, yyyy}, so it can't be removed.";
                return RedirectToAction(nameof(Index));
            }

            await ClearDayAsync(day);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Removed the questions for {day:MMM d, yyyy}.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- ONE QUESTION AS JSON (to fill the Edit pop-up) ----------
        [HttpGet]
        public async Task<IActionResult> Get(int id)
        {
            var q = await _context.TriviaQuestions.FindAsync(id);
            if (q == null) return NotFound();

            return Json(new TriviaQuestionFormViewModel
            {
                QuestionId = q.QuestionId,
                Question = q.Question,
                ChoiceA = q.ChoiceA,
                ChoiceB = q.ChoiceB,
                ChoiceC = q.ChoiceC,
                ChoiceD = q.ChoiceD,
                CorrectChoice = q.CorrectChoice,
                Hint = q.Hint,
                Explanation = q.Explanation,
                Points = q.Points,
                Topic = q.Topic ?? "",
                PlayDate = q.PlayDate
            });
        }

        // ---------- ADD (QuestionId = 0) OR EDIT ----------
        // No play date = the question goes to the question bank.
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(TriviaQuestionFormViewModel model)
        {
            // All 4 choices must be different
            var choices = new[] { model.ChoiceA, model.ChoiceB, model.ChoiceC, model.ChoiceD }
                .Select(c => (c ?? "").Trim().ToLower())
                .Where(c => c.Length > 0)
                .ToList();
            if (choices.Count == 4 && choices.Distinct().Count() < 4)
            {
                ModelState.AddModelError(nameof(model.ChoiceA), "The 4 choices must all be different.");
            }

            if (!string.IsNullOrWhiteSpace(model.Question))
            {
                var text = model.Question.Trim().ToLower();

                if (model.PlayDate.HasValue)
                {
                    // Same question can't be used twice on the same day
                    var day = model.PlayDate.Value.Date;
                    var next = day.AddDays(1);
                    var duplicate = await _context.TriviaQuestions.AnyAsync(q =>
                        q.QuestionId != model.QuestionId
                        && q.Question.ToLower() == text
                        && q.PlayDate >= day && q.PlayDate < next);
                    if (duplicate)
                    {
                        ModelState.AddModelError(nameof(model.Question), "This question is already set for that day.");
                    }
                }
                else
                {
                    // Same question can't be in the bank twice
                    var duplicate = await _context.TriviaQuestions.AnyAsync(q =>
                        q.QuestionId != model.QuestionId
                        && q.Question.ToLower() == text
                        && q.PlayDate == null);
                    if (duplicate)
                    {
                        ModelState.AddModelError(nameof(model.Question), "This question is already in the question bank.");
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = string.Join(" ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .Distinct());
                return RedirectToAction(nameof(Index));
            }

            TriviaQuestion? question;
            if (model.QuestionId == 0)
            {
                question = new TriviaQuestion();
                _context.TriviaQuestions.Add(question);
            }
            else
            {
                question = await _context.TriviaQuestions.FindAsync(model.QuestionId);
                if (question == null)
                {
                    TempData["Error"] = "Question not found.";
                    return RedirectToAction(nameof(Index));
                }
            }

            question.Question = model.Question.Trim();
            question.ChoiceA = model.ChoiceA.Trim();
            question.ChoiceB = model.ChoiceB.Trim();
            question.ChoiceC = model.ChoiceC.Trim();
            question.ChoiceD = model.ChoiceD.Trim();
            question.CorrectChoice = model.CorrectChoice;
            question.Hint = model.Hint?.Trim();
            question.Explanation = model.Explanation?.Trim();
            question.Points = model.Points;
            question.Topic = model.Topic.Trim();
            question.PlayDate = model.PlayDate?.Date;

            await _context.SaveChangesAsync();

            var where = question.PlayDate.HasValue
                ? $"for {question.PlayDate.Value:MMM d, yyyy}"
                : "to the question bank";
            TempData["Success"] = model.QuestionId == 0 ? $"Question added {where}." : "Question updated.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- DELETE ----------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var question = await _context.TriviaQuestions.FindAsync(id);
            if (question == null)
            {
                TempData["Error"] = "Question not found.";
                return RedirectToAction(nameof(Index));
            }

            // Don't break games that already started on that day
            if (question.PlayDate.HasValue && await HasStartedAsync(question.PlayDate.Value.Date))
            {
                TempData["Error"] = "Residents already started playing on that day, so this question can't be deleted.";
                return RedirectToAction(nameof(Index));
            }

            _context.TriviaQuestions.Remove(question);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Question deleted.";
            return RedirectToAction(nameof(Index));
        }

        // ================= HELPERS =================

        // Has any resident started the trivia on that day?
        private Task<bool> HasStartedAsync(DateTime day) =>
            _context.TriviaDailyAttempts.AnyAsync(a => a.PlayDay == day);

        // Clears a day: copies of bank questions are removed;
        // questions that only existed on that day are moved back to the bank (nothing is lost).
        private async Task ClearDayAsync(DateTime day)
        {
            var next = day.AddDays(1);
            var dated = await _context.TriviaQuestions
                .Where(q => q.PlayDate >= day && q.PlayDate < next)
                .ToListAsync();

            if (dated.Count == 0) return;

            var bankKeys = (await _context.TriviaQuestions
                    .Where(q => q.PlayDate == null)
                    .Select(q => new { q.Topic, q.Question })
                    .ToListAsync())
                .Select(q => Key(q.Topic, q.Question))
                .ToHashSet();

            foreach (var q in dated)
            {
                var key = Key(q.Topic, q.Question);
                if (bankKeys.Contains(key))
                {
                    _context.TriviaQuestions.Remove(q);
                }
                else
                {
                    q.PlayDate = null;
                    bankKeys.Add(key);
                }
            }
        }

        private static string Key(string? topic, string question) =>
            (topic ?? "").Trim().ToLower() + "|" + question.Trim().ToLower();
    }
}