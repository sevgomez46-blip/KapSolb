using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using KapSolb.Controllers;
using KapSolb.Data;
using KapSolb.Models;
using KapSolb.Models.Enums;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NUnit.Framework;

namespace KapSolb.Tests
{
    [TestFixture]
    public class AssistanceRequestTests
    {
        private ApplicationDbContext _db = null!;
        private RequestsController _controller = null!;

        private const string MorningSlot =
            "Morning (8:00 AM - 11:00 AM)";

        [SetUp]
        public void Setup()
        {
            var options =
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .ConfigureWarnings(w =>
                        w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                    .Options;

            _db = new ApplicationDbContext(options);

            _db.Users.Add(new User
            {
                UserId = 1,
                BarangayHealthId = "01-0001",
                FirstName = "Juan",
                LastName = "Dela Cruz",
                Address = "Test Address",
                Email = "juan@example.com",
                ContactNo = "09123456789",
                PasswordHash = "TestPasswordHash",
                NotifyMedicine = true
            });

            _db.Services.Add(new Service
            {
                ServiceId = 1,
                Category = ServiceSeeder.AssistanceCategory,
                ServiceName = "Medicine Request"
            });

            _db.SaveChanges();

            var httpContext = new DefaultHttpContext();

            httpContext.User = new ClaimsPrincipal(
                new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, "1"),
                    new Claim(ClaimTypes.Name, "Juan Dela Cruz"),
                    new Claim("HealthId", "01-0001")
                }, "TestAuthentication"));

            _controller = new RequestsController(_db)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = httpContext
                },

                TempData = new TempDataDictionary(
                    httpContext,
                    new TestTempDataProvider())
            };
        }

        [TearDown]
        public void TearDown()
        {
            _controller.Dispose();
            _db.Dispose();
        }

        private RequestAssistanceViewModel ValidRequest()
        {
            return new RequestAssistanceViewModel
            {
                ServiceId = 1,
                RequestDetails = "Request for prescribed medicine",
                ClaimMethod = "Pick-up at Health Center",
                PreferredClaimDate =
                    DateTime.UtcNow.AddHours(8).Date.AddDays(1),
                PickupTimeSlot = MorningSlot,
                PatientType = "Self",
                PatientName = "Juan Dela Cruz",
                BarangayHealthId = "01-0001",
                Notes = "For maintenance medicine"
            };
        }

        // TC-12: Valid request for self
        [Test]
        public async Task TC12_Request_ValidSelfRequest()
        {
            // Arrange
            var model = ValidRequest();

            // Act
            var result = await _controller.Create(model);

            // Assert
            Assert.That(result, Is.TypeOf<RedirectToActionResult>());

            var redirect = (RedirectToActionResult)result;

            Assert.That(redirect.ActionName, Is.EqualTo("Mine"));
            Assert.That(_db.AssistanceRequests.Count(), Is.EqualTo(1));

            var saved = _db.AssistanceRequests.Single();

            Assert.That(saved.UserId, Is.EqualTo(1));
            Assert.That(saved.Status, Is.EqualTo(RequestStatus.Pending));
            Assert.That(saved.PatientType, Is.EqualTo("Self"));
            Assert.That(saved.PatientName, Is.EqualTo("Juan Dela Cruz"));
            Assert.That(saved.PickupTimeSlot, Is.EqualTo(MorningSlot));
            Assert.That(saved.Notes, Is.EqualTo(model.Notes));
            Assert.That(saved.AccountBarangayHealthId,
                Is.EqualTo("01-0001"));
        }

        // TC-12: Valid request for another person
        [Test]
        public async Task TC12_Request_ValidOtherPerson()
        {
            // Arrange
            var model = ValidRequest();

            model.PatientType = "Other";
            model.PatientName = "Maria Dela Cruz";
            model.Relationship = "Child";
            model.BarangayHealthId = "99-9999";

            // Act
            var result = await _controller.Create(model);

            // Assert
            Assert.That(result, Is.TypeOf<RedirectToActionResult>());
            Assert.That(_db.AssistanceRequests.Count(), Is.EqualTo(1));

            var saved = _db.AssistanceRequests.Single();

            Assert.That(saved.PatientType, Is.EqualTo("Other"));
            Assert.That(saved.PatientName, Is.EqualTo("Maria Dela Cruz"));
            Assert.That(saved.Relationship, Is.EqualTo("Child"));
            Assert.That(saved.Status, Is.EqualTo(RequestStatus.Pending));

            // The account owner's actual Health ID must be retained.
            Assert.That(saved.AccountBarangayHealthId,
                Is.EqualTo("01-0001"));
        }

        // TC-13: Missing pickup time
        [Test]
        public async Task TC13_Request_MissingPickupTime()
        {
            // Arrange
            var model = ValidRequest();
            model.PickupTimeSlot = "";

            // Act
            var result = await _controller.Create(model);

            // Assert
            AssertRejected(result, "Request.PickupTimeSlot");
        }

        // TC-13: Past claim date
        [Test]
        public async Task TC13_Request_PastClaimDate()
        {
            // Arrange
            var model = ValidRequest();

            model.PreferredClaimDate =
                DateTime.UtcNow.AddHours(8).Date.AddDays(-1);

            // Act
            var result = await _controller.Create(model);

            // Assert
            AssertRejected(result, "Request.PreferredClaimDate");
        }

        // TC-13: Missing request details
        [Test]
        public async Task TC13_Request_MissingDetails()
        {
            // Arrange
            var model = ValidRequest();
            model.RequestDetails = "";

            // Act
            var result = await _controller.Create(model);

            // Assert
            AssertRejected(result, "Request.RequestDetails");
        }

        // TC-13: Missing relationship
        [Test]
        public async Task TC13_Request_MissingRelationship()
        {
            // Arrange
            var model = ValidRequest();

            model.PatientType = "Other";
            model.PatientName = "Maria Dela Cruz";
            model.Relationship = "";

            // Act
            var result = await _controller.Create(model);

            // Assert
            AssertRejected(result, "Request.Relationship");
        }

        private void AssertRejected(
            IActionResult result,
            string errorKey)
        {
            Assert.That(result, Is.TypeOf<RedirectToActionResult>());

            var redirect = (RedirectToActionResult)result;

            Assert.That(redirect.ActionName, Is.EqualTo("Index"));
            Assert.That(_controller.ModelState.IsValid, Is.False);
            Assert.That(
                _controller.ModelState.ContainsKey(errorKey),
                Is.True);

            Assert.That(_db.AssistanceRequests.Count(), Is.Zero);
            Assert.That(_controller.TempData["Error"], Is.Not.Null);
        }

        private class TestTempDataProvider : ITempDataProvider
        {
            public System.Collections.Generic.IDictionary<string, object>
                LoadTempData(HttpContext context)
            {
                return new System.Collections.Generic.Dictionary
                    <string, object>();
            }

            public void SaveTempData(
                HttpContext context,
                System.Collections.Generic.IDictionary<string, object> values)
            {
            }
        }
    }
}