using System;
using System.Linq;
using System.Threading.Tasks;
using KapSolb.Data;
using KapSolb.Models.Enums;
using KapSolb.Services;
using KapSolb.Services.Interfaces;
using KapSolb.ViewModels;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;

namespace KapSolb.Tests
{
    [TestFixture]
    public class AnnouncementTests
    {
        private ApplicationDbContext _db = null!;
        private AnnouncementService _service = null!;
        private Mock<INotificationService> _notifications = null!;

        [SetUp]
        public void Setup()
        {
            var options =
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .Options;

            _db = new ApplicationDbContext(options);

            _notifications = new Mock<INotificationService>();

            _notifications.Setup(n =>
                n.NotifyAllResidentsAsync(
                    NotificationType.Advisory,
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int>()))
                .ReturnsAsync(1);

            _service = new AnnouncementService(
                _db, _notifications.Object);
        }

        private AnnouncementFormViewModel CreateValidForm()
        {
            return new AnnouncementFormViewModel
            {
                Title = "Dengue Prevention",
                Type = "Advisory",
                Message = "Keep your surroundings clean.",
                Schedule = null,
                Location = null,
                SendSms = false
            };
        }

        [TearDown]
        public void TearDown()
        {
            _db.Dispose();
        }

        [Test]
        public async Task TC19_Announcement_CreateValid()
        {
            // Arrange
            var model = CreateValidForm();

            // Act
            var result = await _service.CreateAsync(model, 1);

            // Assert
            var saved = await _db.Announcements.SingleAsync();

            Assert.Multiple(() =>
            {
                Assert.That(saved.Title,
                    Is.EqualTo(model.Title));

                Assert.That(saved.Message,
                    Is.EqualTo(model.Message));

                Assert.That(saved.Type,
                    Is.EqualTo("Advisory"));

                Assert.That(saved.PostedBy,
                    Is.EqualTo(1));

                Assert.That(result,
                    Does.Contain("posted"));
            });
        }

        [Test]
        public async Task TC19_Announcement_UpdateExisting()
        {
            // Arrange
            var model = CreateValidForm();

            await _service.CreateAsync(model, 1);

            var saved = await _db.Announcements.SingleAsync();

            model.Id = saved.AnnouncementId;
            model.Title = "Updated Health Advisory";
            model.Message = "Remove stagnant water.";

            // Act
            var result = await _service.UpdateAsync(model);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result.Ok, Is.True);

                Assert.That(saved.Title,
                    Is.EqualTo("Updated Health Advisory"));

                Assert.That(saved.Message,
                    Is.EqualTo("Remove stagnant water."));
            });
        }

        [Test]
        public async Task TC19_Announcement_DeleteExisting()
        {
            // Arrange
            await _service.CreateAsync(CreateValidForm(), 1);

            var saved = await _db.Announcements.SingleAsync();

            // Act
            var result = await _service.DeleteAsync(
                saved.AnnouncementId);

            // Assert
            Assert.That(result.Ok, Is.True);

            Assert.That(
                await _db.Announcements.CountAsync(),
                Is.EqualTo(0));
        }

        [Test]
        public async Task TC19_Announcement_RejectMissingRecord()
        {
            // Arrange
            var model = CreateValidForm();
            model.Id = 999;

            // Act
            var result = await _service.UpdateAsync(model);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result.Ok, Is.False);

                Assert.That(result.Message,
                    Is.EqualTo("Announcement not found."));
            });
        }

        [Test]
        public async Task TC19_Announcement_FilterByType()
        {
            // Arrange
            var advisory = CreateValidForm();

            var urgent = CreateValidForm();
            urgent.Title = "Urgent Health Notice";
            urgent.Type = "Urgent";

            await _service.CreateAsync(advisory, 1);
            await _service.CreateAsync(urgent, 1);

            // Act
            var result = await _service.GetPageAsync(
                null, "Urgent", new AnnouncementFormViewModel());

            // Assert
            Assert.That(result.Items.Count(), Is.EqualTo(1));

            Assert.That(result.Items.Single().Type,
                Is.EqualTo("Urgent"));
        }

        [Test]
        public async Task TC19_Announcement_SearchByTitle()
        {
            // Arrange
            var first = CreateValidForm();

            var second = CreateValidForm();
            second.Title = "Vaccination Schedule";

            await _service.CreateAsync(first, 1);
            await _service.CreateAsync(second, 1);

            // Act
            var result = await _service.GetPageAsync(
                "Dengue", null, new AnnouncementFormViewModel());

            // Assert
            Assert.That(result.Items.Count(), Is.EqualTo(1));

            Assert.That(result.Items.Single().Title,
                Is.EqualTo("Dengue Prevention"));
        }
    }
}