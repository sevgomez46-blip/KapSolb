using System.Security.Claims;
using KapSolb.Services.Interfaces;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = "AdminCookie")]
    public class StockController : Controller
    {
        private const string ExpiryMessage = "The expiry date must be after today.";

        private readonly IStockService _stock;

        public StockController(IStockService stock)
        {
            _stock = stock;
        }

        private int CurrentAdminId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<IActionResult> Index(string? search, string? category, string? status)
        {
            var vm = await _stock.GetPageAsync(search, category, status,
                                               new StockUpdateViewModel(), new NewMedicineViewModel());
            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Update([Bind(Prefix = "UpdateStock")] StockUpdateViewModel model)
        {
            if (model.MedicineId.HasValue && !await _stock.MedicineExistsAsync(model.MedicineId.Value))
                ModelState.AddModelError("UpdateStock.MedicineId", "Choose a medicine.");

            if (model.ExpiryDate.HasValue && model.ExpiryDate.Value.Date <= DateTime.Today)
                ModelState.AddModelError("UpdateStock.ExpiryDate", ExpiryMessage);

            if (!ModelState.IsValid)
            {
                ViewData["ShowModal"] = "update";
                var vm = await _stock.GetPageAsync(null, null, null, model, new NewMedicineViewModel());
                return View("Index", vm);
            }

            TempData["Success"] = await _stock.UpdateStockAsync(model, CurrentAdminId);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(Prefix = "NewMedicine")] NewMedicineViewModel model)
        {
            var name = (model.Name ?? string.Empty).Trim();
            if (name.Length > 0 && await _stock.NameExistsAsync(name))
                ModelState.AddModelError("NewMedicine.Name", "This medicine is already in the list.");

            if (model.ExpiryDate.HasValue && model.ExpiryDate.Value.Date <= DateTime.Today)
                ModelState.AddModelError("NewMedicine.ExpiryDate", ExpiryMessage);

            if (!ModelState.IsValid)
            {
                ViewData["ShowModal"] = "new";
                var vm = await _stock.GetPageAsync(null, null, null, new StockUpdateViewModel(), model);
                return View("Index", vm);
            }

            TempData["Success"] = await _stock.AddMedicineAsync(model, CurrentAdminId);
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Movements(int id)
        {
            var list = await _stock.GetMovementsAsync(id);
            return Json(list.Select(m => new
            {
                date = m.CreatedAt.ToString("MMM d, yyyy h:mm tt"),
                change = m.ChangeQty,
                reason = m.Reason
            }));
        }
    }
}