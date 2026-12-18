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
using Moq;
using NUnit.Framework;

namespace KapSolb.Tests
{
    [TestFixture]
    public class AppointmentTests
    {
        private ApplicationDbContext _db = null!;
        private AppointmentsController _controller = null!;

        private const string MorningSlot =
            "Morning (8:00 AM - 11:00 AM)";

        private static DateTime Tomorrow =>
            DateTime.UtcNow.AddHours(8).Date.AddDays(1);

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
                FirstName = "Juan",
                LastName = "Dela Cruz",
                BarangayHealthId = "01-1234",
                Address = "Purok 3",
                Email = "juan@example.com",
                ContactNo = "09123456789",
                PasswordHash = "TestHash",
                NotifyAppointments = true
            });

            _db.Services.Add(new Service
            {
                ServiceId = 1,
                Category = "Consultation",
                ServiceName = "General Consultation"
            });

            _db.SaveChanges();

            var httpContext = new DefaultHttpContext();

            httpContext.User = new ClaimsPrincipal(
                new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, "1"),
                    new Claim(ClaimTypes.Name, "Juan Dela Cruz"),
                    new Claim("HealthId", "01-1234")
                }, "TestAuthentication"));

            _controller = new AppointmentsController(_db)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = httpContext
                },

                TempData = new TempDataDictionary(
                    httpContext,
                    Mock.Of<ITempDataProvider>())
            };
        }

        [TearDown]
        public void TearDown()
        {
            _controller.Dispose();
            _db.Dispose();
        }

        private static BookAppointmentViewModel ValidBooking()
        {
            return new BookAppointmentViewModel
            {
                ServiceId = 1,
                PreferredDate = Tomorrow,
                TimeSlot = MorningSlot,
                PatientType = "Self",
                PatientName = "Juan Dela Cruz",
                BarangayHealthId = "01-1234",
                Notes = "General checkup"
            };
        }

        // TC-10: Valid appointment booking
        [Test]
        public async Task TC10_Appointment_ValidBooking()
        {
            // Arrange
            var model = ValidBooking();

            // Act
            var result = await _controller.Book(model);

            // Assert
            Assert.That(result,
                Is.TypeOf<RedirectToActionResult>());

            var redirect = (RedirectToActionResult)result;

            Assert.That(redirect.ActionName,
                Is.EqualTo("Mine"));

            Assert.That(_db.Appointments.Count(),
                Is.EqualTo(1));

            var saved = _db.Appointments.Single();

            Assert.Multiple(() =>
            {
                Assert.That(saved.UserId, Is.EqualTo(1));

                Assert.That(saved.ServiceId, Is.EqualTo(1));

                Assert.That(saved.Status,
                    Is.EqualTo(AppointmentStatus.Pending));

                Assert.That(saved.PatientName,
                    Is.EqualTo("Juan Dela Cruz"));

                Assert.That(saved.PatientBarangayHealthId,
                    Is.EqualTo("01-1234"));

                Assert.That(saved.AppointmentDate,
                    Is.EqualTo(model.PreferredDate.Date));

                Assert.That(saved.TimeSlot,
                    Is.EqualTo(MorningSlot));

                Assert.That(saved.Code,
                    Does.StartWith("APT-"));

                Assert.That(_db.Notifications.Count(),
                    Is.EqualTo(1));
            });
        }

        // TC-10: Booking for another person
        [Test]
        public async Task TC10_Appointment_BookingForOther()
        {
            // Arrange
            var model = ValidBooking();

            model.PatientType = "Other";
            model.PatientName = "Maria Dela Cruz";
            model.Relationship = "Parent";
            model.BarangayHealthId = "99-9999";

            // Act
            var result = await _controller.Book(model);

            // Assert
            Assert.That(result,
                Is.TypeOf<RedirectToActionResult>());

            var saved = _db.Appointments.Single();

            Assert.Multiple(() =>
            {
                Assert.That(saved.PatientType,
                    Is.EqualTo("Other"));

                Assert.That(saved.PatientName,
                    Is.EqualTo("Maria Dela Cruz"));

                Assert.That(saved.Relationship,
                    Is.EqualTo("Parent"));

                Assert.That(saved.PatientBarangayHealthId,
                    Is.EqualTo("01-1234"));

                Assert.That(saved.Status,
                    Is.EqualTo(AppointmentStatus.Pending));
            });
        }

        // TC-11: Reject past appointment date
        [Test]
        public async Task TC11_Appointment_PastDateRejected()
        {
            // Arrange
            var model = ValidBooking();

            model.PreferredDate =
                DateTime.UtcNow.AddHours(8).Date.AddDays(-1);

            // Act
            var result = await _controller.Book(model);

            // Assert
            Assert.That(result, Is.TypeOf<ViewResult>());

            Assert.That(_controller.ModelState.IsValid,
                Is.False);

            Assert.That(
                _controller.ModelState.ContainsKey(
                    "Book.PreferredDate"),
                Is.True);

            Assert.That(_db.Appointments.Count(),
                Is.EqualTo(0));
        }

        // TC-11: Reject invalid time slot
        [Test]
        public async Task TC11_Appointment_InvalidSlotRejected()
        {
            // Arrange
            var model = ValidBooking();
            model.TimeSlot = "Invalid time slot";

            // Act
            var result = await _controller.Book(model);

            // Assert
            Assert.That(result, Is.TypeOf<ViewResult>());

            Assert.That(_controller.ModelState.IsValid,
                Is.False);

            Assert.That(
                _controller.ModelState.ContainsKey(
                    "Book.TimeSlot"),
                Is.True);

            Assert.That(_db.Appointments.Count(),
                Is.EqualTo(0));
        }

        // TC-11: Reject duplicate appointment
        [Test]
        public async Task TC11_Appointment_DuplicateRejected()
        {
            // Arrange
            var first = await _controller.Book(ValidBooking());

            Assert.That(first,
                Is.TypeOf<RedirectToActionResult>());

            // Act
            var result = await _controller.Book(ValidBooking());

            // Assert
            Assert.That(result, Is.TypeOf<ViewResult>());

            Assert.That(_controller.ModelState.IsValid,
                Is.False);

            Assert.That(
                _controller.ModelState.ContainsKey(
                    "Book.TimeSlot"),
                Is.True);

            Assert.That(_db.Appointments.Count(),
                Is.EqualTo(1));
        }

        // TC-11: Missing relationship for another patient
        [Test]
        public async Task TC11_Appointment_MissingRelationship()
        {
            // Arrange
            var model = ValidBooking();

            model.PatientType = "Other";
            model.PatientName = "Maria Dela Cruz";
            model.Relationship = null;

            // Act
            var result = await _controller.Book(model);

            // Assert
            Assert.That(result, Is.TypeOf<ViewResult>());

            Assert.That(_controller.ModelState.IsValid,
                Is.False);

            Assert.That(
                _controller.ModelState.ContainsKey(
                    "Book.Relationship"),
                Is.True);

            Assert.That(_db.Appointments.Count(),
                Is.EqualTo(0));
        }
    }
}
