using KapSolb.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KapSolb.Controllers
{
    public class StockController : Controller
    {
        // TEMPORARY sample data. The backend will replace this with StockService + the database.
        private static readonly List<StockRowViewModel> _medicines = new()
        {
            new() { Id = 1, Name = "Losartan 50mg",       Category = "Maintenance", Quantity = 420, ExpiryDate = new DateTime(2027, 12, 31) },
            new() { Id = 2, Name = "Amoxicillin 500mg",   Category = "Antibiotics", Quantity = 120, ExpiryDate = DateTime.Today.AddDays(45) },
            new() { Id = 3, Name = "Paracetamol 500mg",   Category = "Emergency",   Quantity = 30,  ExpiryDate = new DateTime(2027, 6, 30) },
            new() { Id = 4, Name = "Ascorbic Acid 500mg", Category = "Vitamins",    Quantity = 450, ExpiryDate = new DateTime(2028, 3, 15) },
            new() { Id = 5, Name = "Metformin 500mg",     Category = "Maintenance", Quantity = 200, ExpiryDate = new DateTime(2027, 9, 30) },
        };

        private static readonly List<string> _categories = new()
        {
            "Maintenance", "Antibiotics", "Vitamins", "Emergency"
        };

        private static DateTime _lastSync = DateTime.Today.AddHours(8.75); // 8:45 AM

        // ---------- PAGE ----------
        [HttpGet]
        public IActionResult Index(string? search, string? category, bool restock = false)
        {
            return View(BuildPage(search, category, restock, new StockUpdateViewModel(), new NewMedicineViewModel()));
        }

        // ---------- UPDATE STOCK ----------
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Update([Bind(Prefix = "UpdateStock")] StockUpdateViewModel model)
        {
            var med = _medicines.Find(m => m.Id == model.MedicineId);
            if (model.MedicineId.HasValue && med == null)
                ModelState.AddModelError("UpdateStock.MedicineId", "Choose a medicine.");

            if (!ModelState.IsValid)
            {
                ViewData["ShowModal"] = "update";
                return View("Index", BuildPage(null, null, false, model, new NewMedicineViewModel()));
            }

            med!.Quantity = model.Quantity!.Value;
            med.ExpiryDate = model.ExpiryDate!.Value;
            if (med.Quantity > med.MaxQuantity) med.MaxQuantity = med.Quantity;

            _lastSync = DateTime.Now;
            TempData["Success"] = $"{med.Name} updated to {med.Quantity} pcs.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- ADD MEDICINE ----------
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Create([Bind(Prefix = "NewMedicine")] NewMedicineViewModel model)
        {
            var name = (model.Name ?? string.Empty).Trim();
            if (_medicines.Exists(m => m.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                ModelState.AddModelError("NewMedicine.Name", "This medicine is already in the list.");

            if (!ModelState.IsValid)
            {
                ViewData["ShowModal"] = "new";
                return View("Index", BuildPage(null, null, false, new StockUpdateViewModel(), model));
            }

            var nextId = _medicines.Max(m => m.Id) + 1;
            _medicines.Add(new StockRowViewModel
            {
                Id = nextId,
                Name = name,
                Category = model.Category,
                Quantity = model.Quantity!.Value,
                MaxQuantity = Math.Max(500, model.Quantity.Value),
                ExpiryDate = model.ExpiryDate!.Value
            });

            _lastSync = DateTime.Now;
            TempData["Success"] = $"{name} added to the inventory.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- helper ----------
        private static MedicineStocksViewModel BuildPage(string? search, string? category, bool restock,
                                                         StockUpdateViewModel update, NewMedicineViewModel add)
        {
            IEnumerable<StockRowViewModel> rows = _medicines;

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                rows = rows.Where(m => m.Name.Contains(s, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(category))
                rows = rows.Where(m => m.Category == category);

            if (restock)
                rows = rows.Where(m => m.StatusKey != "in");

            return new MedicineStocksViewModel
            {
                Rows = rows.OrderBy(m => m.Name).ToList(),
                AllMedicines = _medicines.OrderBy(m => m.Name).ToList(),
                CriticalCount = _medicines.Count(m => m.StatusKey == "critical"),
                LowCount = _medicines.Count(m => m.StatusKey == "low"),
                InStockCount = _medicines.Count(m => m.StatusKey == "in"),
                ExpiringCount = _medicines.Count(m => m.IsExpiringSoon),
                Search = search,
                Category = category,
                Restock = restock,
                Categories = _categories,
                UpdateStock = update,
                NewMedicine = add,
                LastSync = _lastSync
            };
        }
    }
}