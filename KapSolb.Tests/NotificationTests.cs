using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Collections.Generic;
using KapSolb.Controllers;
using KapSolb.Data;
using KapSolb.Models;
using KapSolb.Models.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace KapSolb.Tests
{
    [TestFixture]
    public class NotificationTests
    {
        private SqliteConnection _connection = null!;
        private ApplicationDbContext _db = null!;
        private NotificationsController _controller = null!;

        [SetUp]
        public void Setup()
        {
            _connection = new SqliteConnection(
                "Data Source=:memory:");

            _connection.Open();

            var options =
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseSqlite(_connection)
                    .Options;

            _db = new ApplicationDbContext(options);
            _db.Database.EnsureCreated();

            _db.Users.AddRange(
                CreateUser(1),
                CreateUser(2));

            _db.SaveChanges();

            _db.Notifications.AddRange(
                new Notification
                {
                    NotificationId = 1,
                    UserId = 1,
                    Type = NotificationType.Trivia,
                    Title = "Daily Trivia Reminder",
                    Message = "Play today's trivia game.",
                    IsRead = false
                },
                new Notification
                {
                    NotificationId = 2,
                    UserId = 1,
                    Type = NotificationType.Trivia,
                    Title = "Trivia Completed",
                    Message = "You completed today's trivia.",
                    IsRead = false
                },
                new Notification
                {
                    NotificationId = 3,
                    UserId = 2,
                    Type = NotificationType.Trivia,
                    Title = "Daily Reminder",
                    Message = "Another resident's notification.",
                    IsRead = false
                });

            _db.SaveChanges();

            var httpContext = new DefaultHttpContext();

            httpContext.User = new ClaimsPrincipal(
                new ClaimsIdentity(new[]
                {
                    new Claim(
                        ClaimTypes.NameIdentifier, "1")
                }, "TestAuthentication"));

            _controller = new NotificationsController(_db)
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
            _connection.Dispose();
        }

        private static User CreateUser(int id)
        {
            return new User
            {
                UserId = id,
                BarangayHealthId = $"01-000{id}",
                FirstName = "Test",
                LastName = $"Resident{id}",
                Address = "Test Address",
                Email = $"resident{id}@example.com",
                ContactNo = "09123456789",
                PasswordHash = "TestPasswordHash"
            };
        }

        // TC-14: Mark a notification as read
        [Test]
        public async Task TC14_Notification_MarkRead()
        {
            // Arrange
            int notificationId = 1;

            // Act
            var result = await _controller.MarkRead(
                notificationId, null);

            // Assert
            Assert.That(result,
                Is.TypeOf<RedirectToActionResult>());

            _db.ChangeTracker.Clear();

            var saved = _db.Notifications
                .Single(n => n.NotificationId == notificationId);

            Assert.That(saved.IsRead, Is.True);

            Assert.That(_db.Notifications.Count(n =>
                n.UserId == 1 && !n.IsRead), Is.EqualTo(1));
        }

        // TC-14: Opening details marks notification as read
        [Test]
        public async Task TC14_Notification_OpenDetails()
        {
            // Arrange
            int notificationId = 1;

            // Act
            var result = await _controller.OpenDetails(
                notificationId);

            // Assert
            Assert.That(result, Is.TypeOf<JsonResult>());

            var json = (JsonResult)result;

            Assert.That(json.Value, Is.Not.Null);

            var unreadCount = json.Value!.GetType()
                .GetProperty("unreadCount")!
                .GetValue(json.Value);

            Assert.That(unreadCount, Is.EqualTo(1));

            _db.ChangeTracker.Clear();

            Assert.That(_db.Notifications
                .Single(n => n.NotificationId == notificationId)
                .IsRead, Is.True);
        }

        // TC-14: Mark all current user's notifications as read
        [Test]
        public async Task TC14_Notification_MarkAllRead()
        {
            // Arrange
            int currentUserId = 1;

            // Act
            var result = await _controller.MarkAllRead(null);

            // Assert
            Assert.That(result,
                Is.TypeOf<RedirectToActionResult>());

            _db.ChangeTracker.Clear();

            Assert.That(_db.Notifications.Count(n =>
                n.UserId == currentUserId && !n.IsRead),
                Is.Zero);

            Assert.That(_db.Notifications
                .Single(n => n.NotificationId == 3)
                .IsRead, Is.False);
        }

        // TC-14: Reject access to another user's notification
        [Test]
        public async Task TC14_Notification_OtherUserRejected()
        {
            // Arrange
            int otherUserNotificationId = 3;

            // Act
            var result = await _controller.OpenDetails(
                otherUserNotificationId);

            // Assert
            Assert.That(result, Is.TypeOf<NotFoundResult>());

            Assert.That(_db.Notifications
                .Single(n => n.NotificationId ==
                    otherUserNotificationId)
                .IsRead, Is.False);
        }

        // TC-14: Reject nonexistent notification
        [Test]
        public async Task TC14_Notification_NotFound()
        {
            // Arrange
            int invalidId = 999;

            // Act
            var result = await _controller.OpenDetails(
                invalidId);

            // Assert
            Assert.That(result, Is.TypeOf<NotFoundResult>());
        }

        private class TestTempDataProvider : ITempDataProvider
        {
            public IDictionary<string, object> LoadTempData(
                HttpContext context)
            {
                return new Dictionary<string, object>();
            }

            public void SaveTempData(
                HttpContext context,
                IDictionary<string, object> values)
            {
            }
        }
    }
}