using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KapSolb.Data;
using KapSolb.Models;
using KapSolb.Services;
using KapSolb.ViewModels;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace KapSolb.Tests
{
    [TestFixture]
    public class DoctorTests
    {
        private ApplicationDbContext _db = null!;
        private DoctorService _service = null!;

        [SetUp]
        public void Setup()
        {
            var options =
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .Options;

            _db = new ApplicationDbContext(options);

            _db.Departments.Add(new Department
            {
                DepartmentId = 1,
                Name = "General Medicine"
            });

            _db.SaveChanges();

            _service = new DoctorService(_db);
        }

        private DoctorFormViewModel CreateValidForm()
        {
            return new DoctorFormViewModel
            {
                FullName = "Dr. Test Cruz",
                Department = "General Medicine",
                Room = "Room 1",
                Days = new List<string>
                {
                    "Mon", "Tue", "Wed"
                },
                Hours = "8:00 AM - 5:00 PM",
                IsAvailable = true
            };
        }

        [TearDown]
        public void TearDown()
        {
            _db.Dispose();
        }

        [Test]
        public async Task TC20_Doctor_AddValidDoctor()
        {
            // Arrange
            var model = CreateValidForm();

            // Act
            var errors =
                await _service.ValidateNewDoctorAsync(model);

            Assert.That(errors, Is.Empty);

            var result = await _service.CreateAsync(model);

            // Assert
            var saved = await _db.Doctors.SingleAsync();

            Assert.Multiple(() =>
            {
                Assert.That(saved.FullName,
                    Is.EqualTo(model.FullName));

                Assert.That(saved.DepartmentId,
                    Is.EqualTo(1));

                Assert.That(saved.Room,
                    Is.EqualTo("Room 1"));

                Assert.That(saved.IsAvailable,
                    Is.True);

                Assert.That(saved.StartTime,
                    Is.EqualTo(TimeSpan.FromHours(8)));

                Assert.That(saved.EndTime,
                    Is.EqualTo(TimeSpan.FromHours(17)));

                Assert.That(result,
                    Does.Contain("was added"));
            });
        }

        [Test]
        public async Task TC20_Doctor_RejectDuplicateDoctor()
        {
            // Arrange
            var model = CreateValidForm();

            await _service.CreateAsync(model);

            // Act
            var errors =
                await _service.ValidateNewDoctorAsync(model);

            // Assert
            Assert.That(errors.ContainsKey("FullName"),
                Is.True);

            Assert.That(errors["FullName"],
                Is.EqualTo(
                    "This doctor is already in the list."));
        }

        [Test]
        public async Task TC20_Doctor_RejectInvalidHours()
        {
            // Arrange
            var model = CreateValidForm();

            model.Hours = "6:00 AM - 7:00 PM";

            // Act
            var errors =
                await _service.ValidateNewDoctorAsync(model);

            // Assert
            Assert.That(errors.ContainsKey("Hours"),
                Is.True);

            Assert.That(errors["Hours"],
                Does.Contain("clinic hours"));
        }

        [Test]
        public async Task TC20_Doctor_RejectMissingWorkingDays()
        {
            // Arrange
            var model = CreateValidForm();

            model.Days.Clear();

            // Act
            var errors =
                await _service.ValidateNewDoctorAsync(model);

            // Assert
            Assert.That(errors.ContainsKey("Days"),
                Is.True);

            Assert.That(errors["Days"],
                Is.EqualTo(
                    "Pick at least one working day."));
        }

        [Test]
        public async Task TC20_Doctor_UpdateSchedule()
        {
            // Arrange
            await _service.CreateAsync(CreateValidForm());

            var doctor = await _db.Doctors.SingleAsync();

            var model = new EditScheduleViewModel
            {
                Id = doctor.DoctorId,
                Room = "Room 2",
                Days = new List<string>
                {
                    "Mon", "Wed", "Fri"
                },
                Hours = "9:00 AM - 3:00 PM"
            };

            // Act
            var result =
                await _service.SaveScheduleAsync(model);

            _db.ChangeTracker.Clear();

            var saved = await _db.Doctors.SingleAsync();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result.Ok, Is.True);

                Assert.That(saved.Room,
                    Is.EqualTo("Room 2"));

                Assert.That(saved.DutyDays,
                    Is.EqualTo("Mon,Wed,Fri"));

                Assert.That(saved.StartTime,
                    Is.EqualTo(TimeSpan.FromHours(9)));

                Assert.That(saved.EndTime,
                    Is.EqualTo(TimeSpan.FromHours(15)));
            });
        }

        [Test]
        public async Task TC20_Doctor_ToggleAvailability()
        {
            // Arrange
            await _service.CreateAsync(CreateValidForm());

            var doctor = await _db.Doctors.SingleAsync();

            int id = doctor.DoctorId;

            // Act
            var unavailable = await _service.ToggleAsync(id);

            _db.ChangeTracker.Clear();

            var first = await _db.Doctors.SingleAsync();

            // Assert
            Assert.That(unavailable.Ok, Is.True);
            Assert.That(first.IsAvailable, Is.False);

            // Act
            var available = await _service.ToggleAsync(id);

            _db.ChangeTracker.Clear();

            var second = await _db.Doctors.SingleAsync();

            // Assert
            Assert.That(available.Ok, Is.True);
            Assert.That(second.IsAvailable, Is.True);
        }
    }
}