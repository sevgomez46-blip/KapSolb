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
        private readonly ApplicationDbContext _context;

        public TriviaManagementController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ---------- LIST ----------
        // View: @model List<KapSolb.Models.TriviaQuestion>
        [HttpGet]
        public async Task<IActionResult> Index(string? search, string? topic, DateTime? date)
        {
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

            ViewData["Search"] = search;
            ViewData["Topic"] = topic;
            ViewData["Date"] = date?.ToString("yyyy-MM-dd");
            ViewData["Topics"] = await _context.TriviaQuestions
                .Select(q => q.Topic).Distinct().OrderBy(t => t).ToListAsync();
            ViewData["TodayCount"] = await _context.TriviaQuestions
                .CountAsync(q => q.PlayDate >= DateTime.Today && q.PlayDate < DateTime.Today.AddDays(1));
            ViewData["TotalCount"] = await _context.TriviaQuestions.CountAsync();

            var questions = await query
                .OrderByDescending(q => q.PlayDate)
                .ThenBy(q => q.QuestionId)
                .ToListAsync();

            return View(questions);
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
                Topic = q.Topic,
                PlayDate = q.PlayDate
            });
        }

        // ---------- ADD (QuestionId = 0) OR EDIT ----------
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

            // Same question can't be used twice on the same day
            if (model.PlayDate.HasValue && !string.IsNullOrWhiteSpace(model.Question))
            {
                var day = model.PlayDate.Value.Date;
                var next = day.AddDays(1);
                var text = model.Question.Trim().ToLower();
                var duplicate = await _context.TriviaQuestions.AnyAsync(q =>
                    q.QuestionId != model.QuestionId
                    && q.Question.ToLower() == text
                    && q.PlayDate >= day && q.PlayDate < next);
                if (duplicate)
                {
                    ModelState.AddModelError(nameof(model.Question), "This question is already set for that day.");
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
            question.PlayDate = model.PlayDate!.Value.Date;

            await _context.SaveChangesAsync();

            TempData["Success"] = model.QuestionId == 0 ? "Question added." : "Question updated.";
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

            _context.TriviaQuestions.Remove(question);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Question deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}