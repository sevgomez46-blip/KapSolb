using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using KapSolb.Controllers;
using KapSolb.Data;
using KapSolb.Models;
using KapSolb.Services;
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
    public class StockTests
    {
        private ApplicationDbContext _db = null!;
        private StockController _controller = null!;

        [SetUp]
        public void Setup()
        {
            var options =
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .Options;

            _db = new ApplicationDbContext(options);

            _db.Medicines.Add(new Medicine
            {
                MedicineId = 1,
                Name = "Paracetamol",
                Category = "Emergency",
                Quantity = 100,
                Unit = "pcs",
                LowStockLevel = 100,
                ExpiryDate = DateTime.Today.AddMonths(6),
                UpdatedAt = DateTime.Now
            });

            _db.SaveChanges();

            var service = new StockService(_db);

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
                    "AdminCookie"));

            _controller = new StockController(service)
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

        [TearDown]
        public void TearDown()
        {
            _controller.Dispose();
            _db.Dispose();
        }

        private static NewMedicineViewModel ValidMedicine()
        {
            return new NewMedicineViewModel
            {
                Name = "Vitamin C",
                Category = "Vitamins",
                Quantity = 200,
                ExpiryDate = DateTime.Today.AddMonths(6)
            };
        }

        private static StockUpdateViewModel ValidUpdate()
        {
            return new StockUpdateViewModel
            {
                MedicineId = 1,
                Quantity = 250,
                ExpiryDate = DateTime.Today.AddMonths(6)
            };
        }

        [Test]
        public async Task TC18_Stock_AddValidMedicine()
        {
            // Arrange
            var model = ValidMedicine();

            // Act
            var result = await _controller.Create(model);

            var medicine = await _db.Medicines
                .SingleAsync(m => m.Name == "Vitamin C");

            var movement = await _db.StockMovements
                .SingleAsync(m =>
                    m.MedicineId == medicine.MedicineId);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result,
                    Is.TypeOf<RedirectToActionResult>());

                Assert.That(medicine.Quantity,
                    Is.EqualTo(200));

                Assert.That(medicine.Category,
                    Is.EqualTo("Vitamins"));

                Assert.That(movement.ChangeQty,
                    Is.EqualTo(200));

                Assert.That(movement.Reason,
                    Is.EqualTo("Initial stock"));

                Assert.That(_controller.TempData["Success"],
                    Is.EqualTo(
                        "Vitamin C added to the inventory."));
            });
        }

        [Test]
        public async Task TC18_Stock_RejectDuplicateMedicine()
        {
            // Arrange
            var model = ValidMedicine();
            model.Name = " paracetamol ";

            // Act
            var result = await _controller.Create(model);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result,
                    Is.TypeOf<ViewResult>());

                Assert.That(_controller.ModelState.IsValid,
                    Is.False);

                Assert.That(
                    _controller.ModelState["NewMedicine.Name"]!
                        .Errors[0].ErrorMessage,
                    Is.EqualTo(
                        "This medicine is already in the list."));

                Assert.That(_db.Medicines.Count(),
                    Is.EqualTo(1));

                Assert.That(_db.StockMovements.Count(),
                    Is.Zero);
            });
        }

        [Test]
        public async Task TC18_Stock_RejectExpiredMedicine()
        {
            // Arrange
            var model = ValidMedicine();
            model.ExpiryDate = DateTime.Today.AddDays(-1);

            // Act
            var result = await _controller.Create(model);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result,
                    Is.TypeOf<ViewResult>());

                Assert.That(_controller.ModelState.IsValid,
                    Is.False);

                Assert.That(
                    _controller.ModelState[
                        "NewMedicine.ExpiryDate"]!
                        .Errors[0].ErrorMessage,
                    Is.EqualTo(
                        "The expiry date must be after today."));

                Assert.That(_db.Medicines.Count(),
                    Is.EqualTo(1));

                Assert.That(_db.StockMovements.Count(),
                    Is.Zero);
            });
        }

        [Test]
        public async Task TC18_Stock_UpdateValidQuantity()
        {
            // Arrange
            var model = ValidUpdate();

            // Act
            var result = await _controller.Update(model);

            var medicine = await _db.Medicines.FindAsync(1);

            var movement = await _db.StockMovements
                .SingleAsync(m => m.MedicineId == 1);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result,
                    Is.TypeOf<RedirectToActionResult>());

                Assert.That(medicine!.Quantity,
                    Is.EqualTo(250));

                Assert.That(movement.ChangeQty,
                    Is.EqualTo(150));

                Assert.That(movement.Reason,
                    Is.EqualTo("Restock"));

                Assert.That(_controller.TempData["Success"],
                    Is.EqualTo(
                        "Paracetamol updated to 250 pcs."));
            });
        }

        [Test]
        public async Task TC18_Stock_RejectNonexistentMedicine()
        {
            // Arrange
            var model = ValidUpdate();
            model.MedicineId = 999;

            // Act
            var result = await _controller.Update(model);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result,
                    Is.TypeOf<ViewResult>());

                Assert.That(_controller.ModelState.IsValid,
                    Is.False);

                Assert.That(
                    _controller.ModelState[
                        "UpdateStock.MedicineId"]!
                        .Errors[0].ErrorMessage,
                    Is.EqualTo("Choose a medicine."));

                Assert.That(_db.Medicines.Single().Quantity,
                    Is.EqualTo(100));

                Assert.That(_db.StockMovements.Count(),
                    Is.Zero);
            });
        }

        [Test]
        public async Task TC18_Stock_RejectInvalidExpiryUpdate()
        {
            // Arrange
            var model = ValidUpdate();
            model.ExpiryDate = DateTime.Today;

            // Act
            var result = await _controller.Update(model);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result,
                    Is.TypeOf<ViewResult>());

                Assert.That(_controller.ModelState.IsValid,
                    Is.False);

                Assert.That(
                    _controller.ModelState[
                        "UpdateStock.ExpiryDate"]!
                        .Errors[0].ErrorMessage,
                    Is.EqualTo(
                        "The expiry date must be after today."));

                Assert.That(_db.Medicines.Single().Quantity,
                    Is.EqualTo(100));

                Assert.That(_db.StockMovements.Count(),
                    Is.Zero);
            });
        }
    }
}