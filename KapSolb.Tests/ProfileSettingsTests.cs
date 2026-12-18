using System;
using System.Security.Claims;
using System.Threading.Tasks;
using KapSolb.Controllers;
using KapSolb.Data;
using KapSolb.Models;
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
    public class ProfileSettingsTests
    {
        private ApplicationDbContext _db = null!;
        private ProfileController _profile = null!;
        private SettingsController _settings = null!;
        private Mock<IAuthenticationService> _auth = null!;

        [SetUp]
        public void Setup()
        {
            var options =
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .Options;

            _db = new ApplicationDbContext(options);

            _db.Users.AddRange(
                new User
                {
                    UserId = 1,
                    FirstName = "Juan",
                    LastName = "Dela Cruz",
                    Email = "juan@example.com",
                    BarangayHealthId = "01-0270",
                    Address = "Manila",
                    ContactNo = "09123456789",
                    PasswordHash = "TestHash"
                },
                new User
                {
                    UserId = 2,
                    FirstName = "Maria",
                    LastName = "Santos",
                    Email = "maria@example.com",
                    BarangayHealthId = "01-0271",
                    Address = "Manila",
                    ContactNo = "09987654321",
                    PasswordHash = "TestHash"
                }
            );

            _db.SaveChanges();

            _auth = new Mock<IAuthenticationService>();

            _profile = new ProfileController(
                _db, _auth.Object);

            _settings = new SettingsController(
                _db, _auth.Object);

            ConfigureController(_profile);
            ConfigureController(_settings);
        }

        private static void ConfigureController(
            Controller controller)
        {
            var context = new DefaultHttpContext();

            context.User = new ClaimsPrincipal(
                new ClaimsIdentity(
                    new[]
                    {
                        new Claim(
                            ClaimTypes.NameIdentifier, "1"),
                        new Claim(
                            ClaimTypes.Name, "Juan Dela Cruz")
                    },
                    "TestAuthentication"));

            controller.ControllerContext =
                new ControllerContext
                {
                    HttpContext = context
                };

            controller.TempData = new TempDataDictionary(
                context,
                Mock.Of<ITempDataProvider>());
        }

        private static EditProfileViewModel ValidProfile()
        {
            return new EditProfileViewModel
            {
                FirstName = "Juan",
                LastName = "Dela Cruz",
                Email = "juan@example.com",
                Address = "Updated Manila Address",
                ContactNo = "09123456789",
                BarangayHealthId = "01-0270",
                Birthdate = new DateTime(2000, 1, 1),
                Sex = "Male"
            };
        }

        [TearDown]
        public void TearDown()
        {
            _profile.Dispose();
            _settings.Dispose();
            _db.Dispose();
        }

        [Test]
        public async Task TC15_Profile_ValidUpdate()
        {
            // Arrange
            var model = ValidProfile();
            model.FirstName = "John";

            // Act
            var result = await _profile.Edit(model);

            // Assert
            var user = await _db.Users.FindAsync(1);

            Assert.Multiple(() =>
            {
                Assert.That(result,
                    Is.TypeOf<RedirectToActionResult>());

                Assert.That(user!.FirstName,
                    Is.EqualTo("John"));

                Assert.That(user.Address,
                    Is.EqualTo("Updated Manila Address"));

                Assert.That(_profile.TempData["Success"],
                    Is.EqualTo("Your profile has been updated."));
            });
        }

        [Test]
        public async Task TC15_Profile_DuplicateEmailRejected()
        {
            // Arrange
            var model = ValidProfile();
            model.Email = "maria@example.com";

            // Act
            var result = await _profile.Edit(model);

            // Assert
            var user = await _db.Users.FindAsync(1);

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.TypeOf<ViewResult>());

                Assert.That(_profile.ModelState.IsValid,
                    Is.False);

                Assert.That(
                    _profile.ModelState.ContainsKey("Email"),
                    Is.True);

                Assert.That(user!.Email,
                    Is.EqualTo("juan@example.com"));
            });
        }

        [Test]
        public async Task TC15_Profile_FutureBirthdateRejected()
        {
            // Arrange
            var model = ValidProfile();
            model.Birthdate = DateTime.Today.AddDays(1);

            // Act
            var result = await _profile.Edit(model);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result, Is.TypeOf<ViewResult>());

                Assert.That(_profile.ModelState.IsValid,
                    Is.False);

                Assert.That(
                    _profile.ModelState.ContainsKey("Birthdate"),
                    Is.True);
            });
        }

        [Test]
        public async Task TC15_Profile_HealthIdProtected()
        {
            // Arrange
            var model = ValidProfile();
            model.BarangayHealthId = "99-9999";

            // Act
            await _profile.Edit(model);

            // Assert
            var user = await _db.Users.FindAsync(1);

            Assert.That(user!.BarangayHealthId,
                Is.EqualTo("01-0270"));
        }

        [Test]
        public async Task TC15_Settings_SaveNotifications()
        {
            // Arrange
            var model = new SettingsViewModel
            {
                NotifyAppointments = false,
                NotifyMedicine = true,
                NotifyAdvisories = false,
                NotifyTrivia = true
            };

            // Act
            var result =
                await _settings.SaveNotifications(model);

            // Assert
            var user = await _db.Users.FindAsync(1);

            Assert.Multiple(() =>
            {
                Assert.That(result,
                    Is.TypeOf<RedirectToActionResult>());

                Assert.That(user!.NotifyAppointments, Is.False);
                Assert.That(user.NotifyMedicine, Is.True);
                Assert.That(user.NotifyAdvisories, Is.False);
                Assert.That(user.NotifyTrivia, Is.True);

                Assert.That(_settings.TempData["Success"],
                    Is.EqualTo("Notification settings saved."));
            });
        }

        [Test]
        public async Task TC15_Settings_ResetDefaults()
        {
            // Arrange
            var user = await _db.Users.FindAsync(1);

            user!.NotifyAppointments = false;
            user.NotifyMedicine = false;
            user.NotifyAdvisories = false;
            user.NotifyTrivia = false;

            await _db.SaveChangesAsync();

            // Act
            await _settings.ResetDefaults();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(user.NotifyAppointments, Is.True);
                Assert.That(user.NotifyMedicine, Is.True);
                Assert.That(user.NotifyAdvisories, Is.True);
                Assert.That(user.NotifyTrivia, Is.True);
            });
        }

        [Test]
        public async Task TC15_Settings_SamePasswordRejected()
        {
            // Arrange
            var model = new ChangePasswordViewModel
            {
                CurrentPassword = "SamplePassword123!",
                NewPassword = "SamplePassword123!"
            };

            // Act
            var result =
                await _settings.ChangePassword(model);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result,
                    Is.TypeOf<RedirectToActionResult>());

                Assert.That(_settings.TempData["Error"],
                    Is.EqualTo(
                        "New password must be different from the current one."));
            });
        }
    }
}