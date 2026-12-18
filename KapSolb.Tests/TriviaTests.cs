using System;
using System.Linq;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using KapSolb.Controllers;
using KapSolb.Data;
using KapSolb.Models;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace KapSolb.Tests
{
    [TestFixture]
    public class TriviaTests
    {
        private ApplicationDbContext _db = null!;
        private TriviaController _controller = null!;
        private DateTime _today;

        [SetUp]
        public void Setup()
        {
            var options =
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .Options;

            _db = new ApplicationDbContext(options);

            _today = DateTime.UtcNow.AddHours(8).Date;

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "1")
            };

            var identity = new ClaimsIdentity(claims, "Test");

            var httpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(identity)
            };

            httpContext.Request.Headers["X-Trivia-Play-Day"] =
                _today.ToString(
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture);

            _controller = new TriviaController(_db)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = httpContext
                }
            };

            _db.TriviaQuestions.Add(new TriviaQuestion
            {
                QuestionId = 1,
                Topic = "Health Trivia",
                Question = "Which habit promotes good hygiene?",
                ChoiceA = "Washing hands",
                ChoiceB = "Avoiding baths",
                ChoiceC = "Sharing toothbrushes",
                ChoiceD = "Never washing hands",
                CorrectChoice = "A",
                Hint = "Think about cleanliness.",
                Explanation = "Handwashing promotes good hygiene.",
                Points = 10,
                PlayDate = _today
            });

            _db.TriviaDailyAttempts.Add(new TriviaDailyAttempt
            {
                UserId = 1,
                PlayDay = _today,
                QuestionIdsJson = "[1]",
                AnswersJson = "[]",
                Score = 0,
                IsFinished = false,
                StartedAt = DateTime.UtcNow.AddHours(8),
                RowVersion = new byte[8]
            });

            _db.SaveChanges();
        }

        [TearDown]
        public void TearDown()
        {
            _controller.Dispose();
            _db.Dispose();
        }

        // TC-08: Correct, incorrect and skipped answers

        [TestCase("A", 10)]
        [TestCase("B", 0)]
        [TestCase(null, 0)]
        public async Task TC08_Trivia_ScoreCalculation(
            string? choice,
            int expectedScore)
        {
            // Arrange
            var input = new TriviaAnswerInputViewModel
            {
                QuestionId = 1,
                Choice = choice
            };

            // Act
            var result = await _controller.Answer(input);

            // Assert
            Assert.That(result, Is.TypeOf<JsonResult>());

            var json = (JsonResult)result;

            using var response = JsonDocument.Parse(
                JsonSerializer.Serialize(json.Value));

            Assert.That(
                response.RootElement
                    .GetProperty("pointsEarned").GetInt32(),
                Is.EqualTo(expectedScore));

            var attempt =
                await _db.TriviaDailyAttempts.SingleAsync();

            Assert.That(
                attempt.Score,
                Is.EqualTo(expectedScore));
        }

        // TC-08: Repeated answers must not increase score

        [Test]
        public async Task TC08_Trivia_DuplicateAnswerNotCounted()
        {
            // Arrange
            var input = new TriviaAnswerInputViewModel
            {
                QuestionId = 1,
                Choice = "A"
            };

            // Act
            await _controller.Answer(input);
            await _controller.Answer(input);

            // Assert
            var attempt =
                await _db.TriviaDailyAttempts.SingleAsync();

            Assert.That(attempt.Score, Is.EqualTo(10));

            using var answers =
                JsonDocument.Parse(attempt.AnswersJson);

            Assert.That(
                answers.RootElement.GetArrayLength(),
                Is.EqualTo(1));
        }

        // TC-09: Completed trivia cannot be replayed

        [Test]
        public async Task TC09_Trivia_CompletedGameCannotReplay()
        {
            // Arrange
            var attempt =
                await _db.TriviaDailyAttempts.SingleAsync();

            attempt.IsFinished = true;
            attempt.Score = 10;
            attempt.FinishedAt = DateTime.UtcNow.AddHours(8);

            await _db.SaveChangesAsync();

            // Act
            var result = await _controller.Play();

            // Assert
            Assert.That(
                result,
                Is.TypeOf<RedirectToActionResult>());

            var redirect = (RedirectToActionResult)result;

            Assert.That(
                redirect.ActionName,
                Is.EqualTo("Index"));

            Assert.That(
                await _db.TriviaDailyAttempts.CountAsync(),
                Is.EqualTo(1));
        }

        // TC-09: Completed game cannot accept more answers

        [Test]
        public async Task TC09_Trivia_CompletedGameRejectsAnswers()
        {
            // Arrange
            var attempt =
                await _db.TriviaDailyAttempts.SingleAsync();

            attempt.IsFinished = true;
            attempt.Score = 10;

            await _db.SaveChangesAsync();

            var input = new TriviaAnswerInputViewModel
            {
                QuestionId = 1,
                Choice = "A"
            };

            // Act
            var result = await _controller.Answer(input);

            // Assert
            Assert.That(
                result,
                Is.TypeOf<ConflictObjectResult>());

            Assert.That(attempt.Score, Is.EqualTo(10));
        }
    }
}