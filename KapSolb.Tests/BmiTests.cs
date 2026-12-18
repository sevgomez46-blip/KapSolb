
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
    public class BmiTests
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

        // TC-04: Valid metric and imperial measurements
        [TestCase("Metric", 175, 70, 22.9)]
        [TestCase("Imperial", 69, 154, 22.7)]
        public async Task TC04_Bmi_ValidMeasurements(
            string unit,
            double height,
            double weight,
            double expectedBmi)
        {
            // Arrange
            var input = new BmiInputViewModel
            {
                Unit = unit,
                Height = (decimal)height,
                Weight = (decimal)weight,
                Age = 26,
                Sex = "Male"
            };

            // Act
            var result = await _controller.Bmi(input);

            // Assert
            Assert.That(result, Is.TypeOf<JsonResult>());

            var json = (JsonResult)result;

            Assert.That(json.Value,
                Is.TypeOf<BmiResultViewModel>());

            var bmi = (BmiResultViewModel)json.Value!;

            Assert.That(bmi.Bmi,
                Is.EqualTo(Math.Round((decimal)expectedBmi, 1)));

            Assert.That(bmi.Status, Is.EqualTo("Normal"));

            Assert.That(_db.BmiRecords.Count(),
                Is.EqualTo(1));

            var saved = _db.BmiRecords.Single();

            Assert.That(saved.BmiValue,
                Is.EqualTo(Math.Round((decimal)expectedBmi, 1)));

            Assert.That(saved.UserId, Is.EqualTo(1));
        }

        // TC-05: Invalid height or weight
        [TestCase(0, 70)]
        [TestCase(175, 0)]
        public async Task TC05_Bmi_InvalidMeasurements(
            int height, int weight)
        {
            // Arrange
            var input = new BmiInputViewModel
            {
                Unit = "Metric",
                Height = height,
                Weight = weight,
                Age = 26,
                Sex = "Male"
            };

            // Act
            var result = await _controller.Bmi(input);

            // Assert
            Assert.That(result,
                Is.TypeOf<BadRequestObjectResult>());

            Assert.That(_db.BmiRecords.Count(), Is.Zero);
        }

        // TC-05: Missing age
        [Test]
        public async Task TC05_Bmi_MissingAge()
        {
            // Arrange
            var input = new BmiInputViewModel
            {
                Unit = "Metric",
                Height = 175,
                Weight = 70,
                Age = null,
                Sex = "Male"
            };

            // Act
            var result = await _controller.Bmi(input);

            // Assert
            Assert.That(result,
                Is.TypeOf<BadRequestObjectResult>());

            Assert.That(_db.BmiRecords.Count(), Is.Zero);
        }

        // TC-05: Missing gender
        [Test]
        public async Task TC05_Bmi_MissingGender()
        {
            // Arrange
            var input = new BmiInputViewModel
            {
                Unit = "Metric",
                Height = 175,
                Weight = 70,
                Age = 26,
                Sex = ""
            };

            // Act
            var result = await _controller.Bmi(input);

            // Assert
            Assert.That(result,
                Is.TypeOf<BadRequestObjectResult>());

            Assert.That(_db.BmiRecords.Count(), Is.Zero);
        }
    }
}
