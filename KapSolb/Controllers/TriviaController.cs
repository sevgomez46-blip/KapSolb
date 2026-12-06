using System.Security.Claims;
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

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // GET /Trivia   (home: topic, highest score, streak)
        public async Task<IActionResult> Index()
        {
            int userId = CurrentUserId;
            var questions = await GetTodaysQuestionsAsync();

            var vm = new TriviaHomeViewModel();
            vm.Topic = TopicOf(questions);
            vm.QuestionCount = Math.Min(QuestionsPerGame, questions.Count);
            vm.TotalPoints = questions.Take(QuestionsPerGame).Sum(q => q.Points);
            vm.HighestScore = await HighestScoreAsync(userId);
            vm.CurrentStreak = await StreakAsync(userId);

            return View(vm);
        }

        // GET /Trivia/Play   (5 random questions from today's set)
        public async Task<IActionResult> Play()
        {
            var questions = await GetTodaysQuestionsAsync();

            var picked = questions
                .OrderBy(q => Random.Shared.Next())
                .Take(QuestionsPerGame)
                .ToList();

            var vm = new TriviaPlayViewModel();
            vm.Topic = TopicOf(questions);
            foreach (var q in picked)
            {
                vm.Questions.Add(ToQuestionViewModel(q));
            }

            return View(vm);
        }

        // POST /Trivia/Answer   (JSON: check one answer)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Answer([FromBody] TriviaAnswerInputViewModel input)
        {
            if (input == null)
            {
                return BadRequest(new { error = "No answer received." });
            }

            var q = await _db.TriviaQuestions.FindAsync(input.QuestionId);
            if (q == null)
            {
                return NotFound(new { error = "Question not found." });
            }

            bool correct = IsCorrect(q, input.Choice);

            var result = new TriviaAnswerResultViewModel();
            result.Correct = correct;
            result.CorrectChoice = q.CorrectChoice.Trim().ToUpper();
            result.Explanation = q.Explanation;
            result.PointsEarned = correct ? q.Points : 0;

            return Json(result);
        }

        // POST /Trivia/Finish   (JSON: score the whole round on the server and save it)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Finish([FromBody] TriviaFinishInputViewModel input)
        {
            int userId = CurrentUserId;
            var answers = input?.Answers ?? new List<TriviaAnswerInputViewModel>();

            // Only today's questions count, one answer per question, max 5
            var todaysIds = (await GetTodaysQuestionsAsync())
                .Select(q => q.QuestionId)
                .ToHashSet();

            answers = answers
                .Where(a => todaysIds.Contains(a.QuestionId))
                .GroupBy(a => a.QuestionId)
                .Select(g => g.First())
                .Take(QuestionsPerGame)
                .ToList();

            var ids = answers.Select(a => a.QuestionId).ToList();
            var questions = await _db.TriviaQuestions
                .Where(q => ids.Contains(q.QuestionId))
                .ToListAsync();

            int score = 0;
            foreach (var a in answers)
            {
                var q = questions.FirstOrDefault(x => x.QuestionId == a.QuestionId);
                if (q != null && IsCorrect(q, a.Choice))
                {
                    score += q.Points;
                }
            }

            var record = new TriviaScore();
            record.UserId = userId;
            record.Score = score;
            record.PlayedAt = DateTime.Now;

            _db.TriviaScores.Add(record);
            await _db.SaveChangesAsync();

            var result = new TriviaFinishResultViewModel();
            result.Score = score;
            result.HighestScore = await HighestScoreAsync(userId);
            result.CurrentStreak = await StreakAsync(userId);

            return Json(result);
        }

        // ---------- helpers ----------

        // Today's scheduled questions. If none: the most recent scheduled day.
        // If still none: all questions, so the game is never empty.
        private async Task<List<TriviaQuestion>> GetTodaysQuestionsAsync()
        {
            DateTime today = DateTime.Today;

            var list = await QuestionsOnDayAsync(today);
            if (list.Count > 0) return list;

            DateTime? lastDay = await _db.TriviaQuestions
                .Where(q => q.PlayDate != null && q.PlayDate < today)
                .MaxAsync(q => q.PlayDate);

            if (lastDay != null)
            {
                list = await QuestionsOnDayAsync(lastDay.Value.Date);
                if (list.Count > 0) return list;
            }

            return await _db.TriviaQuestions.ToListAsync();
        }

        private Task<List<TriviaQuestion>> QuestionsOnDayAsync(DateTime day)
        {
            DateTime next = day.AddDays(1);
            return _db.TriviaQuestions
                .Where(q => q.PlayDate >= day && q.PlayDate < next)
                .ToListAsync();
        }

        // The most common topic in the set, or a default
        private static string TopicOf(List<TriviaQuestion> questions)
        {
            var topic = questions
                .Where(q => !string.IsNullOrWhiteSpace(q.Topic))
                .GroupBy(q => q.Topic!.Trim())
                .OrderByDescending(g => g.Count())
                .Select(g => g.Key)
                .FirstOrDefault();

            return topic ?? "Health Trivia";
        }

        private static bool IsCorrect(TriviaQuestion q, string? choice)
        {
            if (string.IsNullOrWhiteSpace(choice)) return false;   // skipped
            return string.Equals(choice.Trim(), q.CorrectChoice.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        private static TriviaQuestionViewModel ToQuestionViewModel(TriviaQuestion q)
        {
            var vm = new TriviaQuestionViewModel();
            vm.QuestionId = q.QuestionId;
            vm.Topic = q.Topic ?? "";
            vm.Question = q.Question;
            vm.Hint = q.Hint;
            vm.Points = q.Points;

            AddChoice(vm, "A", q.ChoiceA);
            AddChoice(vm, "B", q.ChoiceB);
            AddChoice(vm, "C", q.ChoiceC);
            AddChoice(vm, "D", q.ChoiceD);

            return vm;
        }

        private static void AddChoice(TriviaQuestionViewModel vm, string letter, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;   // empty choice = hidden
            var choice = new TriviaChoiceViewModel();
            choice.Letter = letter;
            choice.Text = text;
            vm.Choices.Add(choice);
        }

        private async Task<int> HighestScoreAsync(int userId)
        {
            int? best = await _db.TriviaScores
                .Where(s => s.UserId == userId)
                .MaxAsync(s => (int?)s.Score);

            return best ?? 0;
        }

        // Days in a row with at least one game. Still counts if last played yesterday.
        private async Task<int> StreakAsync(int userId)
        {
            var days = await _db.TriviaScores
                .Where(s => s.UserId == userId)
                .Select(s => s.PlayedAt.Date)
                .Distinct()
                .ToListAsync();

            var played = new HashSet<DateTime>(days);

            DateTime day = DateTime.Today;
            if (!played.Contains(day)) day = day.AddDays(-1);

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