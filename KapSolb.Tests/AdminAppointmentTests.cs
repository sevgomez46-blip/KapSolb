using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using KapSolb.Controllers;
using KapSolb.Data;
using KapSolb.Models;
using KapSolb.Models.Enums;
using KapSolb.Services;
using KapSolb.Services.Interfaces;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;

namespace KapSolb.Tests
{
    [TestFixture]
    public class AdminAppointmentTests
    {
        private ApplicationDbContext _db = null!;
        private AdminAppointmentService _service = null!;
        private AdminAppointmentController _controller = null!;

        [SetUp]
        public void Setup()
        {
            var options =
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .Options;

            _db = new ApplicationDbContext(options);

            _service = new AdminAppointmentService(
                _db,
                Mock.Of<IEmailSmsService>());

            var context = new DefaultHttpContext();

            context.User = new ClaimsPrincipal(
                new ClaimsIdentity(
                    new[]
                    {
                        new Claim(
                            ClaimTypes.NameIdentifier, "1"),
                        new Claim(
                            ClaimTypes.Role, "Admin")
                    },
                    "TestAuthentication"));

            _controller = new AdminAppointmentController(_service)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = context
                },

                TempData = new TempDataDictionary(
                    context,
                    Mock.Of<ITempDataProvider>()),

                Url = Mock.Of<IUrlHelper>()
            };
        }

        private async Task<Appointment> CreateAppointment(
            AppointmentStatus status)
        {
            var appointment = new Appointment
            {
                AppointmentId = 1,
                Code = "APT-TEST-001",
                UserId = 1,
                ServiceId = 1,
                PatientName = "Test Resident",
                PatientBarangayHealthId = "01-0270",
                ContactNo = "09123456789",
                AppointmentDate = DateTime.Today.AddDays(3),
                TimeSlot = ClinicSlots.All.First(),
                DurationMinutes = 30,
                Status = status,
                CreatedAt = DateTime.Now
            };

            _db.Appointments.Add(appointment);
            await _db.SaveChangesAsync();

            return appointment;
        }

        [TearDown]
        public void TearDown()
        {
            _controller.Dispose();
            _db.Dispose();
        }

        [Test]
        public async Task TC17_Admin_ApprovePendingAppointment()
        {
            // Arrange
            await CreateAppointment(AppointmentStatus.Pending);

            // Act
            var result = await _controller.Approve(1, "Pending");

            _db.ChangeTracker.Clear();

            var saved = await _db.Appointments.FindAsync(1);
            var notification =
                await _db.Notifications.SingleAsync();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result,
                    Is.TypeOf<RedirectToActionResult>());

                Assert.That(saved!.Status,
                    Is.EqualTo(AppointmentStatus.Confirmed));

                Assert.That(saved.ApprovedBy,
                    Is.EqualTo(1));

                Assert.That(notification.Title,
                    Is.EqualTo("Appointment confirmed"));

                Assert.That(notification.UserId,
                    Is.EqualTo(1));

                Assert.That(notification.ReferenceId,
                    Is.EqualTo(1));

                Assert.That(notification.IsRead,
                    Is.False);

                Assert.That(_controller.TempData["Success"],
                    Is.EqualTo(
                        "Appointment approved. The patient was notified."));
            });
        }

        [Test]
        public async Task TC17_Admin_RejectNonPendingApproval()
        {
            // Arrange
            await CreateAppointment(AppointmentStatus.Confirmed);

            // Act
            await _controller.Approve(1, "Confirmed");

            _db.ChangeTracker.Clear();

            var saved = await _db.Appointments.FindAsync(1);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(saved!.Status,
                    Is.EqualTo(AppointmentStatus.Confirmed));

                Assert.That(_db.Notifications.Count(),
                    Is.Zero);

                Assert.That(_controller.TempData["Error"],
                    Is.EqualTo(
                        "Only pending appointments can be approved."));
            });
        }

        [Test]
        public async Task TC17_Admin_ValidReschedule()
        {
            // Arrange
            await CreateAppointment(AppointmentStatus.Confirmed);

            var newDate = DateTime.Today.AddDays(7);
            var slot = ClinicSlots.All.First();

            var model = new RescheduleViewModel
            {
                Id = 1,
                NewDate = newDate,
                TimeSlot = slot,
                Reason = "Doctor unavailable."
            };

            // Act
            await _controller.Reschedule(model, "Confirmed");

            _db.ChangeTracker.Clear();

            var saved = await _db.Appointments.FindAsync(1);
            var notification =
                await _db.Notifications.SingleAsync();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(saved!.Status,
                    Is.EqualTo(AppointmentStatus.Rescheduled));

                Assert.That(saved.AppointmentDate.Date,
                    Is.EqualTo(newDate.Date));

                Assert.That(saved.TimeSlot,
                    Is.EqualTo(slot));

                Assert.That(saved.StatusReason,
                    Is.EqualTo("Doctor unavailable."));

                Assert.That(notification.Title,
                    Is.EqualTo("Appointment rescheduled"));

                Assert.That(notification.Message,
                    Does.Contain("Doctor unavailable."));

                Assert.That(_controller.TempData["Success"],
                    Is.Not.Null);
            });
        }

        [Test]
        public async Task TC17_Admin_RescheduleWithoutReason()
        {
            // Arrange
            var appointment = await CreateAppointment(
                AppointmentStatus.Confirmed);

            var originalDate = appointment.AppointmentDate;

            var model = new RescheduleViewModel
            {
                Id = 1,
                NewDate = DateTime.Today.AddDays(7),
                TimeSlot = ClinicSlots.All.First(),
                Reason = ""
            };

            // Act
            await _controller.Reschedule(model, "Confirmed");

            _db.ChangeTracker.Clear();

            var saved = await _db.Appointments.FindAsync(1);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(saved!.Status,
                    Is.EqualTo(AppointmentStatus.Confirmed));

                Assert.That(saved.AppointmentDate,
                    Is.EqualTo(originalDate));

                Assert.That(_db.Notifications.Count(),
                    Is.Zero);

                Assert.That(_controller.TempData["Error"],
                    Is.EqualTo("Write a reason for the patient."));
            });
        }

        [Test]
        public async Task TC17_Admin_CancelWithoutReason()
        {
            // Arrange
            await CreateAppointment(AppointmentStatus.Confirmed);

            // Act
            await _controller.Cancel(1, "", "Confirmed");

            _db.ChangeTracker.Clear();

            var saved = await _db.Appointments.FindAsync(1);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(saved!.Status,
                    Is.EqualTo(AppointmentStatus.Confirmed));

                Assert.That(_db.Notifications.Count(),
                    Is.Zero);

                Assert.That(_controller.TempData["Error"],
                    Is.EqualTo("Write a reason for cancelling."));
            });
        }

        [Test]
        public async Task TC17_Admin_CompleteConfirmedAppointment()
        {
            // Arrange
            await CreateAppointment(AppointmentStatus.Confirmed);

            // Act
            await _controller.Complete(1, "Confirmed");

            _db.ChangeTracker.Clear();

            var saved = await _db.Appointments.FindAsync(1);
            var notification =
                await _db.Notifications.SingleAsync();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(saved!.Status,
                    Is.EqualTo(AppointmentStatus.Completed));

                Assert.That(saved.ServedAt,
                    Is.Not.Null);

                Assert.That(notification.Title,
                    Is.EqualTo("Appointment completed"));

                Assert.That(_controller.TempData["Success"],
                    Is.EqualTo(
                        "Appointment marked as completed."));
            });
        }
    }
}