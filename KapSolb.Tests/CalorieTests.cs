using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using KapSolb.Controllers;
using KapSolb.Data;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace KapSolb.Tests
{
    [TestFixture]
    public class CalorieTests
    {
        private ApplicationDbContext _db = null!;
        private HealthTrackerController _controller = null!;

        [SetUp]
        public void Setup()
        {
            var options =
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .Options;

            _db = new ApplicationDbContext(options);

            var identity = new ClaimsIdentity(
                new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, "1")
                },
                "TestAuthentication");

            _controller = new HealthTrackerController(_db)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext
                    {
                        User = new ClaimsPrincipal(identity)
                    }
                }
            };
        }

        [TearDown]
        public void TearDown()
        {
            _controller.Dispose();
            _db.Dispose();
        }

        private static CalorieInputViewModel CreateValidInput()
        {
            return new CalorieInputViewModel
            {
                Age = 26,
                Sex = "Male",
                Unit = "Metric",
                Height = 175,
                Weight = 70,
                TargetWeight = 70,
                ActivityLevel = "Sedentary",
                ChangePerWeek = 0
            };
        }

        // TC-06: Valid maintenance calorie calculation
        [Test]
        public async Task TC06_Calories_ValidMaintenance()
        {
            // Arrange
            var input = CreateValidInput();

            // Act
            var result = await _controller.Calories(input);

            // Assert
            Assert.That(result, Is.TypeOf<JsonResult>());

            var json = (JsonResult)result;
            var calories = (CalorieResultViewModel)json.Value!;

            Assert.That(calories.PlanAllowed, Is.True);
            Assert.That(calories.Bmr, Is.EqualTo(1669));
            Assert.That(calories.DailyBurn, Is.EqualTo(2003));
            Assert.That(calories.DailyFoodGoal, Is.EqualTo(2003));
            Assert.That(calories.Goal, Is.EqualTo("Maintain"));
            Assert.That(calories.WeeksToGoal, Is.Zero);
            Assert.That(calories.ChangePerWeek, Is.EqualTo(0m));

            Assert.That(_db.CalorieRecords.Count(), Is.EqualTo(1));

            var saved = _db.CalorieRecords.Single();

            Assert.That(saved.DailyFoodGoal, Is.EqualTo(2003));
            Assert.That(saved.UserId, Is.EqualTo(1));
        }

        // TC-06: Valid weight-loss calculation
        [Test]
        public async Task TC06_Calories_ValidWeightLoss()
        {
            // Arrange
            var input = CreateValidInput();
            input.TargetWeight = 65;
            input.ChangePerWeek = 0.25m;

            // Act
            var result = await _controller.Calories(input);

            // Assert
            Assert.That(result, Is.TypeOf<JsonResult>());

            var json = (JsonResult)result;
            var calories = (CalorieResultViewModel)json.Value!;

            Assert.That(calories.PlanAllowed, Is.True);
            Assert.That(calories.Goal, Is.EqualTo("Lose"));
            Assert.That(calories.DailyFoodGoal, Is.EqualTo(1728));
            Assert.That(calories.WeeksToGoal, Is.EqualTo(20));

            Assert.That(_db.CalorieRecords.Count(), Is.EqualTo(1));
        }

        // TC-07: Missing activity level
        [Test]
        public async Task TC07_Calories_MissingActivityLevel()
        {
            // Arrange
            var input = CreateValidInput();
            input.ActivityLevel = "";

            // Act
            var result = await _controller.Calories(input);

            // Assert
            Assert.That(result,
                Is.TypeOf<BadRequestObjectResult>());

            Assert.That(_db.CalorieRecords.Count(), Is.Zero);
        }

        // TC-07: Invalid height
        [Test]
        public async Task TC07_Calories_InvalidHeight()
        {
            // Arrange
            var input = CreateValidInput();
            input.Height = 0;

            // Act
            var result = await _controller.Calories(input);

            // Assert
            Assert.That(result,
                Is.TypeOf<BadRequestObjectResult>());

            Assert.That(_db.CalorieRecords.Count(), Is.Zero);
        }

        // TC-07: Missing weight-change frequency
        [Test]
        public async Task TC07_Calories_MissingFrequency()
        {
            // Arrange
            var input = CreateValidInput();
            input.TargetWeight = 65;
            input.ChangePerWeek = 0;

            // Act
            var result = await _controller.Calories(input);

            // Assert
            Assert.That(result,
                Is.TypeOf<BadRequestObjectResult>());

            Assert.That(_db.CalorieRecords.Count(), Is.Zero);
        }

        // TC-07: Block underweight target
        [Test]
        public async Task TC07_Calories_UnderweightTargetBlocked()
        {
            // Arrange
            var input = CreateValidInput();
            input.TargetWeight = 45;
            input.ChangePerWeek = 0.5m;

            // Act
            var result = await _controller.Calories(input);

            // Assert
            Assert.That(result,
                Is.TypeOf<UnprocessableEntityObjectResult>());

            var response =
                (UnprocessableEntityObjectResult)result;

            var calories =
                (CalorieResultViewModel)response.Value!;

            Assert.That(calories.PlanAllowed, Is.False);
            Assert.That(calories.TargetBmi, Is.EqualTo(14.7m));
            Assert.That(calories.TargetBmiStatus,
                Is.EqualTo("Underweight"));

            Assert.That(calories.DailyFoodGoal, Is.Null);
            Assert.That(calories.Error, Does.Contain("underweight"));

            Assert.That(_db.CalorieRecords.Count(), Is.Zero);
        }
    }
}
