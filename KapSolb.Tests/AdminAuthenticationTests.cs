using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using KapSolb.Controllers;
using KapSolb.Data;
using KapSolb.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using Moq;
using NUnit.Framework;

using AppAuthService =
    KapSolb.Services.Interfaces.IAuthenticationService;

using AspNetAuthService =
    Microsoft.AspNetCore.Authentication.IAuthenticationService;

namespace KapSolb.Tests
{
    [TestFixture]
    public class AdminAuthenticationTests
    {
        private ApplicationDbContext _db = null!;
        private AdminAccountController _controller = null!;
        private Mock<AspNetAuthService> _cookieAuth = null!;
        private ServiceProvider _services = null!;

        private const string ValidPassword = "AdminTest123!";

        [SetUp]
        public void Setup()
        {
            var options =
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .Options;

            _db = new ApplicationDbContext(options);

            var admin = new Admin
            {
                AdminId = 1,
                IdNumber = "12345678",
                FirstName = "Test",
                LastName = "Admin",
                Email = "admin@example.com",
                ContactNo = "09123456789"
            };

            var otherAdmin = new Admin
            {
                AdminId = 2,
                IdNumber = "87654321",
                FirstName = "Other",
                LastName = "Admin",
                Email = "other@example.com",
                ContactNo = "09987654321"
            };

            var hasher = new PasswordHasher<Admin>();

            admin.PasswordHash =
                hasher.HashPassword(admin, ValidPassword);

            otherAdmin.PasswordHash =
                hasher.HashPassword(otherAdmin, ValidPassword);

            _db.Admins.AddRange(admin, otherAdmin);
            _db.SaveChanges();

            _cookieAuth = new Mock<AspNetAuthService>();

            _cookieAuth.Setup(a => a.SignInAsync(
                    It.IsAny<HttpContext>(),
                    It.IsAny<string>(),
                    It.IsAny<ClaimsPrincipal>(),
                    It.IsAny<AuthenticationProperties>()))
                .Returns(Task.CompletedTask);

            _services = new ServiceCollection()
                .AddSingleton<AspNetAuthService>(
                    _cookieAuth.Object)
                .BuildServiceProvider();

            var context = new DefaultHttpContext
            {
                RequestServices = _services
            };

            _controller = new AdminAccountController(
                _db,
                Mock.Of<AppAuthService>());

            _controller.ControllerContext =
                new ControllerContext
                {
                    HttpContext = context
                };

            // Configure TempData
            _controller.TempData = new TempDataDictionary(
                context,
                Mock.Of<ITempDataProvider>());

            // Configure URL helper for redirects
            _controller.Url = Mock.Of<IUrlHelper>();
        }

        private void SetLoginForm(
            string idNumber,
            string email,
            string password)
        {
            _controller.Request.ContentType =
                "application/x-www-form-urlencoded";

            _controller.Request.Form =
                new FormCollection(
                    new Dictionary<string, StringValues>
                    {
                        ["IdNumber"] = idNumber,
                        ["Username"] = email,
                        ["Password"] = password
                    });
        }

        [TearDown]
        public void TearDown()
        {
            _controller.Dispose();
            _db.Dispose();
            _services.Dispose();
        }

        [Test]
        public async Task TC16_Admin_ValidLogin()
        {
            // Arrange
            SetLoginForm(
                "12345678",
                "admin@example.com",
                ValidPassword);

            // Act
            var result = await _controller.LoginPost();

            // Assert
            Assert.That(result,
                Is.TypeOf<RedirectToActionResult>());

            var redirect = (RedirectToActionResult)result;

            Assert.Multiple(() =>
            {
                Assert.That(redirect.ActionName,
                    Is.EqualTo("Dashboard"));

                Assert.That(redirect.ControllerName,
                    Is.EqualTo("Admin"));
            });

            _cookieAuth.Verify(a => a.SignInAsync(
                It.IsAny<HttpContext>(),
                KapSolb.Services.AuthenticationService.AdminCookie,
                It.Is<ClaimsPrincipal>(p =>
                    p.FindFirst(ClaimTypes.NameIdentifier)!.Value == "1"
                    && p.IsInRole("Admin")),
                It.IsAny<AuthenticationProperties>()),
                Times.Once);
        }

        [Test]
        public async Task TC16_Admin_InvalidPassword()
        {
            // Arrange
            SetLoginForm(
                "12345678",
                "admin@example.com",
                "WrongPassword!");

            // Act
            var result = await _controller.LoginPost();

            // Assert
            AssertRejected(
                result,
                "Invalid ID number, e-mail or password.");
        }

        [Test]
        public async Task TC16_Admin_MismatchedIdAndEmail()
        {
            // Arrange
            SetLoginForm(
                "12345678",
                "other@example.com",
                ValidPassword);

            // Act
            var result = await _controller.LoginPost();

            // Assert
            AssertRejected(
                result,
                "Invalid ID number, e-mail or password.");
        }

        [Test]
        public async Task TC16_Admin_MissingCredentials()
        {
            // Arrange
            SetLoginForm("", "", "");

            // Act
            var result = await _controller.LoginPost();

            // Assert
            AssertRejected(
                result,
                "Enter your ID number, e-mail and password.");
        }

        private void AssertRejected(
            IActionResult result,
            string expectedError)
        {
            Assert.That(result, Is.TypeOf<ViewResult>());

            var view = (ViewResult)result;

            Assert.Multiple(() =>
            {
                Assert.That(view.ViewName,
                    Is.EqualTo("Login"));

                Assert.That(_controller.ModelState.IsValid,
                    Is.False);

                Assert.That(
                    _controller.ModelState[string.Empty]!
                        .Errors[0].ErrorMessage,
                    Is.EqualTo(expectedError));
            });

            _cookieAuth.Verify(a => a.SignInAsync(
                It.IsAny<HttpContext>(),
                It.IsAny<string>(),
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<AuthenticationProperties>()),
                Times.Never);
        }
    }
}