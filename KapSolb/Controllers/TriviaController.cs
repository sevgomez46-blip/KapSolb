
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using KapSolb.Data;
using KapSolb.Models;
using KapSolb.Services;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = AuthenticationService.UserScheme)]
    public class TriviaController : Controller
    {
        private const int QuestionsPerGame = 5;

        private readonly ApplicationDbContext _db;

        public TriviaController(ApplicationDbContext db)
        {
            _db = db;
        }

        private int CurrentUserId =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // Philippine date and time
        private static DateTime PhilippineNow =>
            DateTime.UtcNow.AddHours(8);

        private static DateTime Today =>
            PhilippineNow.Date;


        // ==========================================
        // SERVER-RECORDED ANSWER
        // ==========================================

        private sealed class SavedAnswer
        {
            public SavedAnswer() { }

            public int QuestionId { get; set; }

            public string? Choice { get; set; }

            public bool Correct { get; set; }

            public string CorrectChoice { get; set; } = "";

            public string? Explanation { get; set; }

            public int PointsEarned { get; set; }
        }


        // ==========================================
        // TRIVIA HOMEPAGE
        // ==========================================

        public async Task<IActionResult> Index()
        {
            int userId = CurrentUserId;
            DateTime today = Today;

            var attempt = await GetAttemptAsync(userId, today);

            var questions = attempt == null
                ? await GetTodaysQuestionsAsync(today)
                : await GetAttemptQuestionsAsync(attempt);

            bool completed = attempt?.IsFinished == true;

            int? todayScore = completed
                ? attempt!.Score
                : null;

            // Respect scores saved before this feature
            // was introduced.
            if (attempt == null)
            {
                todayScore = await GetLegacyTodayScoreAsync(
                    userId,
                    today
                );

                completed = todayScore.HasValue;
            }

            ViewData["TriviaCompletedToday"] = completed;

            ViewData["TriviaTodayScore"] =
                todayScore.GetValueOrDefault();

            ViewData["TriviaHasAttempt"] =
                attempt != null && !completed;

            var vm = new TriviaHomeViewModel();

            vm.Topic = TopicOf(questions);

            vm.QuestionCount = Math.Min(
                QuestionsPerGame,
                questions.Count
            );

            vm.TotalPoints = questions
                .Take(QuestionsPerGame)
                .Sum(q => q.Points);

            vm.HighestScore = await HighestScoreAsync(userId);

            vm.CurrentStreak = await StreakAsync(userId);

            return View(vm);
        }


        // ==========================================
        // START OR RESUME DAILY TRIVIA
        // ==========================================

        [ResponseCache(
            NoStore = true,
            Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Play()
        {
            int userId = CurrentUserId;
            DateTime today = Today;

            var attempt = await GetAttemptAsync(
                userId,
                today
            );

            // A completed daily game cannot be replayed.
            if (attempt?.IsFinished == true)
            {
                return RedirectToAction(nameof(Index));
            }

            if (attempt == null)
            {
                var legacyScore =
                    await GetLegacyTodayScoreAsync(
                        userId,
                        today
                    );

                if (legacyScore.HasValue)
                {
                    return RedirectToAction(nameof(Index));
                }

                var available =
                    await GetTodaysQuestionsAsync(today);

                var picked = available
                    .OrderBy(q => Random.Shared.Next())
                    .Take(QuestionsPerGame)
                    .ToList();

                if (picked.Count == 0)
                {
                    return View(new TriviaPlayViewModel());
                }

                // Save the assigned questions permanently
                // for this user's daily attempt.
                attempt = new TriviaDailyAttempt
                {
                    UserId = userId,

                    PlayDay = today,

                    QuestionIdsJson = JsonSerializer.Serialize(
                        picked.Select(q => q.QuestionId).ToList()
                    ),

                    AnswersJson = "[]",

                    Score = 0,

                    IsFinished = false,

                    StartedAt = PhilippineNow
                };

                _db.TriviaDailyAttempts.Add(attempt);

                try
                {
                    await _db.SaveChangesAsync();
                }
                catch (DbUpdateException)
                {
                    // Another browser tab may have created
                    // the same daily attempt first.
                    _db.Entry(attempt).State =
                        EntityState.Detached;

                    var existing = await GetAttemptAsync(
                        userId,
                        today
                    );

                    if (existing == null)
                    {
                        throw;
                    }

                    attempt = existing;
                }
            }

            if (attempt.IsFinished)
            {
                return RedirectToAction(nameof(Index));
            }

            var questions =
                await GetAttemptQuestionsAsync(attempt);

            var assignedIds = ReadQuestionIds(attempt);

            // Avoid changing the assigned questions if an
            // administrator deletes one during the game.
            if (questions.Count != assignedIds.Count)
            {
                return Conflict(
                    "A question in today's trivia was removed. " +
                    "Please contact the administrator."
                );
            }

            var vm = new TriviaPlayViewModel();

            vm.Topic = TopicOf(questions);

            foreach (var q in questions)
            {
                vm.Questions.Add(ToQuestionViewModel(q));
            }

            // Used by the frontend to restore game progress.
            ViewData["TriviaDailyState"] = new
            {
                playDay = FormatDay(today),

                score = attempt.Score,

                answers = ReadAnswers(attempt)
            };

            return View(vm);
        }


        // ==========================================
        // CHECK AND SAVE ONE ANSWER
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Answer(
            [FromBody] TriviaAnswerInputViewModel input)
        {
            if (input == null)
            {
                return BadRequest(new
                {
                    error = "No answer received."
                });
            }

            int userId = CurrentUserId;
            DateTime today = Today;

            if (!IsCurrentPlayDay(today))
            {
                return Conflict(new
                {
                    error = "The trivia day has changed. " +
                            "Please reload the game."
                });
            }

            var attempt = await GetAttemptAsync(
                userId,
                today
            );

            if (attempt == null)
            {
                return BadRequest(new
                {
                    error = "Please start today's trivia first."
                });
            }

            if (attempt.IsFinished)
            {
                return Conflict(new
                {
                    error = "You already completed today's trivia."
                });
            }

            var assignedIds = ReadQuestionIds(attempt);

            var answers = ReadAnswers(attempt);

            if (!assignedIds.Contains(input.QuestionId))
            {
                return BadRequest(new
                {
                    error = "This question is not part of your game."
                });
            }

            // An answered question cannot be changed.
            var previous = answers.FirstOrDefault(
                a => a.QuestionId == input.QuestionId
            );

            if (previous != null)
            {
                return AnswerResponse(
                    previous,
                    attempt.Score
                );
            }

            if (answers.Count >= assignedIds.Count ||
                answers.Count >= QuestionsPerGame)
            {
                return Conflict(new
                {
                    error = "All daily questions have been answered."
                });
            }

            // Prevent answering questions out of order.
            int expectedQuestionId =
                assignedIds[answers.Count];

            if (input.QuestionId != expectedQuestionId)
            {
                return BadRequest(new
                {
                    error = "Please answer the current question first."
                });
            }

            var q = await _db.TriviaQuestions.FindAsync(
                input.QuestionId
            );

            if (q == null)
            {
                return NotFound(new
                {
                    error = "Question not found."
                });
            }

            string? choice =
                string.IsNullOrWhiteSpace(input.Choice)
                    ? null
                    : input.Choice.Trim().ToUpperInvariant();

            // Null means Skip.
            if (choice != null &&
                !IsValidChoice(q, choice))
            {
                return BadRequest(new
                {
                    error = "Invalid answer choice."
                });
            }

            bool correct = IsCorrect(q, choice);

            var saved = new SavedAnswer
            {
                QuestionId = q.QuestionId,

                Choice = choice,

                Correct = correct,

                CorrectChoice =
                    q.CorrectChoice.Trim().ToUpperInvariant(),

                Explanation = q.Explanation,

                PointsEarned = correct ? q.Points : 0
            };

            answers.Add(saved);

            attempt.AnswersJson =
                JsonSerializer.Serialize(answers);

            // Calculate the score from saved answers,
            // not from browser-submitted points.
            attempt.Score = answers.Sum(
                a => a.PointsEarned
            );

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                _db.ChangeTracker.Clear();

                var latest = await GetAttemptAsync(
                    userId,
                    today
                );

                if (latest != null && !latest.IsFinished)
                {
                    var existing = ReadAnswers(latest)
                        .FirstOrDefault(
                            a => a.QuestionId == input.QuestionId
                        );

                    if (existing != null)
                    {
                        return AnswerResponse(
                            existing,
                            latest.Score
                        );
                    }
                }

                return Conflict(new
                {
                    error = "Your game changed in another tab. " +
                            "Please reload to resume."
                });
            }

            return AnswerResponse(saved, attempt.Score);
        }


        // ==========================================
        // FINISH DAILY GAME
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Finish(
            [FromBody] TriviaFinishInputViewModel input)
        {
            int userId = CurrentUserId;
            DateTime today = Today;

            if (!IsCurrentPlayDay(today))
            {
                return Conflict(new
                {
                    error = "The trivia day has changed. " +
                            "Please reload the game."
                });
            }

            var attempt = await GetAttemptAsync(
                userId,
                today
            );

            if (attempt == null)
            {
                return BadRequest(new
                {
                    error = "No active trivia game was found."
                });
            }

            // Repeated Finish requests return the same
            // result without creating another score.
            if (attempt.IsFinished)
            {
                return await FinishResponseAsync(
                    userId,
                    attempt.Score
                );
            }

            // Ignore answers sent by the browser.
            // Use only previously saved server answers.
            var answers = ReadAnswers(attempt);

            int score = answers.Sum(
                a => a.PointsEarned
            );

            DateTime now = PhilippineNow;

            attempt.Score = score;

            attempt.IsFinished = true;

            attempt.FinishedAt = now;

            var record = new TriviaScore
            {
                UserId = userId,

                Score = score,

                PlayedAt = now
            };

            _db.TriviaScores.Add(record);

            try
            {
                // Attempt completion and score insertion
                // are saved together.
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                _db.ChangeTracker.Clear();

                var latest = await GetAttemptAsync(
                    userId,
                    today
                );

                if (latest?.IsFinished == true)
                {
                    return await FinishResponseAsync(
                        userId,
                        latest.Score
                    );
                }

                return Conflict(new
                {
                    error = "Your game changed in another tab. " +
                            "Please reload and try again."
                });
            }

            return await FinishResponseAsync(
                userId,
                score
            );
        }


        // ==========================================
        // RESPONSE HELPERS
        // ==========================================

        private IActionResult AnswerResponse(
            SavedAnswer answer,
            int score)
        {
            return Json(new
            {
                questionId = answer.QuestionId,

                choice = answer.Choice,

                correct = answer.Correct,

                correctChoice = answer.CorrectChoice,

                explanation = answer.Explanation,

                pointsEarned = answer.PointsEarned,

                score
            });
        }

        private async Task<IActionResult> FinishResponseAsync(
            int userId,
            int score)
        {
            var result = new TriviaFinishResultViewModel
            {
                Score = score,

                HighestScore =
                    await HighestScoreAsync(userId),

                CurrentStreak =
                    await StreakAsync(userId)
            };

            return Json(result);
        }


        // ==========================================
        // DAILY ATTEMPT HELPERS
        // ==========================================

        private Task<TriviaDailyAttempt?> GetAttemptAsync(
            int userId,
            DateTime today)
        {
            return _db.TriviaDailyAttempts
                .SingleOrDefaultAsync(a =>
                    a.UserId == userId &&
                    a.PlayDay == today
                );
        }

        private static List<int> ReadQuestionIds(
            TriviaDailyAttempt attempt)
        {
            return JsonSerializer.Deserialize<List<int>>(
                attempt.QuestionIdsJson
            ) ?? new List<int>();
        }

        private static List<SavedAnswer> ReadAnswers(
            TriviaDailyAttempt attempt)
        {
            return JsonSerializer.Deserialize<List<SavedAnswer>>(
                attempt.AnswersJson
            ) ?? new List<SavedAnswer>();
        }

        private async Task<List<TriviaQuestion>>
            GetAttemptQuestionsAsync(
                TriviaDailyAttempt attempt)
        {
            var ids = ReadQuestionIds(attempt);

            var questions = await _db.TriviaQuestions
                .Where(q => ids.Contains(q.QuestionId))
                .ToListAsync();

            var byId = questions.ToDictionary(
                q => q.QuestionId
            );

            // Preserve the original question order.
            return ids
                .Where(id => byId.ContainsKey(id))
                .Select(id => byId[id])
                .ToList();
        }

        private Task<int?> GetLegacyTodayScoreAsync(
            int userId,
            DateTime today)
        {
            DateTime next = today.AddDays(1);

            return _db.TriviaScores
                .Where(s =>
                    s.UserId == userId &&
                    s.PlayedAt >= today &&
                    s.PlayedAt < next
                )
                .MaxAsync(s => (int?)s.Score);
        }

        private static string FormatDay(DateTime day)
        {
            return day.ToString(
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture
            );
        }

        private bool IsCurrentPlayDay(DateTime today)
        {
            string requestDay =
                Request.Headers["X-Trivia-Play-Day"]
                    .ToString();

            return string.Equals(
                requestDay,
                FormatDay(today),
                StringComparison.Ordinal
            );
        }


        // ==========================================
        // QUESTION HELPERS
        // ==========================================

        private async Task<List<TriviaQuestion>>
            GetTodaysQuestionsAsync(DateTime today)
        {
            var list = await QuestionsOnDayAsync(today);

            if (list.Count > 0)
            {
                return list;
            }

            DateTime? lastDay = await _db.TriviaQuestions
                .Where(q =>
                    q.PlayDate != null &&
                    q.PlayDate < today
                )
                .MaxAsync(q => q.PlayDate);

            if (lastDay != null)
            {
                list = await QuestionsOnDayAsync(
                    lastDay.Value.Date
                );

                if (list.Count > 0)
                {
                    return list;
                }
            }

            return await _db.TriviaQuestions.ToListAsync();
        }

        private Task<List<TriviaQuestion>>
            QuestionsOnDayAsync(DateTime day)
        {
            DateTime next = day.AddDays(1);

            return _db.TriviaQuestions
                .Where(q =>
                    q.PlayDate >= day &&
                    q.PlayDate < next
                )
                .ToListAsync();
        }

        private static string TopicOf(
            List<TriviaQuestion> questions)
        {
            var topic = questions
                .Where(q =>
                    !string.IsNullOrWhiteSpace(q.Topic)
                )
                .GroupBy(q => q.Topic!.Trim())
                .OrderByDescending(g => g.Count())
                .Select(g => g.Key)
                .FirstOrDefault();

            return topic ?? "Health Trivia";
        }

        private static bool IsValidChoice(
            TriviaQuestion q,
            string choice)
        {
            return choice switch
            {
                "A" => !string.IsNullOrWhiteSpace(q.ChoiceA),

                "B" => !string.IsNullOrWhiteSpace(q.ChoiceB),

                "C" => !string.IsNullOrWhiteSpace(q.ChoiceC),

                "D" => !string.IsNullOrWhiteSpace(q.ChoiceD),

                _ => false
            };
        }

        private static bool IsCorrect(
            TriviaQuestion q,
            string? choice)
        {
            if (string.IsNullOrWhiteSpace(choice))
            {
                return false;
            }

            return string.Equals(
                choice.Trim(),
                q.CorrectChoice.Trim(),
                StringComparison.OrdinalIgnoreCase
            );
        }

        private static TriviaQuestionViewModel
            ToQuestionViewModel(TriviaQuestion q)
        {
            var vm = new TriviaQuestionViewModel
            {
                QuestionId = q.QuestionId,

                Topic = q.Topic ?? "",

                Question = q.Question,

                Hint = q.Hint,

                Points = q.Points
            };

            AddChoice(vm, "A", q.ChoiceA);
            AddChoice(vm, "B", q.ChoiceB);
            AddChoice(vm, "C", q.ChoiceC);
            AddChoice(vm, "D", q.ChoiceD);

            return vm;
        }

        private static void AddChoice(
            TriviaQuestionViewModel vm,
            string letter,
            string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            var choice = new TriviaChoiceViewModel
            {
                Letter = letter,

                Text = text
            };

            vm.Choices.Add(choice);
        }


        // ==========================================
        // HIGHEST SCORE AND STREAK
        // ==========================================

        private async Task<int> HighestScoreAsync(
            int userId)
        {
            int? best = await _db.TriviaScores
                .Where(s => s.UserId == userId)
                .MaxAsync(s => (int?)s.Score);

            return best ?? 0;
        }

        private async Task<int> StreakAsync(int userId)
        {
            var days = await _db.TriviaScores
                .Where(s => s.UserId == userId)
                .Select(s => s.PlayedAt.Date)
                .Distinct()
                .ToListAsync();

            var played = new HashSet<DateTime>(days);

            DateTime day = Today;

            if (!played.Contains(day))
            {
                day = day.AddDays(-1);
            }

            int streak = 0;

            while (played.Contains(day))
            {
                streak++;

                day = day.AddDays(-1);
            }

            return streak;
        }
    }
}
