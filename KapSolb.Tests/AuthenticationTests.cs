using System.Threading.Tasks;
using KapSolb.Controllers;
using KapSolb.Models;
using KapSolb.Services.Interfaces;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using NUnit.Framework;

namespace KapSolb.Tests
{
    [TestFixture]
    public class AuthenticationTests
    {
        private Mock<IAuthenticationService> _auth = null!;
        private AccountController _controller = null!;

        [SetUp]
        public void Setup()
        {
            _auth = new Mock<IAuthenticationService>();

            var httpContext = new DefaultHttpContext();

            _controller = new AccountController(_auth.Object)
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
        }


        // TC-01: Valid resident registration
        [Test]
        public async Task TC01_Register_ValidInformation()
        {
            // Arrange
            var model = new RegisterViewModel
            {
                FirstName = "Alex",
                MiddleName = "Vera",
                LastName = "Santiago",
                Address = "Sampaloc, Manila",
                BarangayHealthId = "01-0274",
                Email = "resident@example.com",
                ContactNo = "09123456789",
                Password = "TestPassword123!"
            };

            _auth.Setup(a => a.RegisterUserAsync(
                It.IsAny<User>(), model.Password))
                .ReturnsAsync((true, string.Empty));

            // Act
            var result = await _controller.Register(model);

            // Assert
            Assert.That(result, Is.TypeOf<RedirectToActionResult>());

            var redirect = (RedirectToActionResult)result;

            Assert.That(redirect.ActionName, Is.EqualTo("Login"));

            Assert.That(
                _controller.TempData["Success"],
                Is.EqualTo("Account created. You can now log in."));

            _auth.Verify(a => a.RegisterUserAsync(
                It.Is<User>(u =>
                    u.Email == model.Email &&
                    u.FirstName == model.FirstName &&
                    u.BarangayHealthId == model.BarangayHealthId),
                model.Password), Times.Once);
        }

        // TC-02: Valid resident login
        [Test]
        public async Task TC02_Login_ValidCredentials()
        {
            // Arrange
            var model = new LoginViewModel
            {
                Username = "resident@example.com",
                Password = "TestPassword123!"
            };

            var user = new User
            {
                Email = model.Username,
                FirstName = "Alex",
                LastName = "Santiago"
            };

            _auth.Setup(a => a.ValidateUserAsync(
                model.Username, model.Password))
                .ReturnsAsync(user);

            _auth.Setup(a => a.SignInUserAsync(
                It.IsAny<HttpContext>(), user, false))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _controller.Login(model);

            // Assert
            Assert.That(result, Is.TypeOf<RedirectToActionResult>());

            var redirect = (RedirectToActionResult)result;

            Assert.That(redirect.ControllerName,
                Is.EqualTo("Dashboard"));

            Assert.That(redirect.ActionName,
                Is.EqualTo("Index"));

            _auth.Verify(a => a.SignInUserAsync(
                It.IsAny<HttpContext>(), user, false),
                Times.Once);
        }

        // TC-03: Invalid resident login
        [Test]
        public async Task TC03_Login_InvalidCredentials()
        {
            // Arrange
            var model = new LoginViewModel
            {
                Username = "resident@example.com",
                Password = "WrongPassword"
            };

            _auth.Setup(a => a.ValidateUserAsync(
                model.Username, model.Password))
                .ReturnsAsync((User?)null);

            // Act
            var result = await _controller.Login(model);

            // Assert
            Assert.That(result, Is.TypeOf<ViewResult>());

            Assert.That(_controller.ModelState.IsValid,
                Is.False);

            Assert.That(
                _controller.ModelState[string.Empty]!
                    .Errors[0].ErrorMessage,
                Is.EqualTo("Invalid credentials."));

            _auth.Verify(a => a.SignInUserAsync(
                It.IsAny<HttpContext>(),
                It.IsAny<User>(),
                It.IsAny<bool>()), Times.Never);
        }
    }
}
