using KapSolb.Services.Interfaces;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = "AdminCookie")]
    public class DoctorController : Controller
    {
        private readonly IDoctorService _doctors;

        public DoctorController(IDoctorService doctors)
        {
            _doctors = doctors;
        }

        // ---------- PAGE ----------
        [HttpGet]
        public async Task<IActionResult> Index(string? dept)
        {
            return View(await _doctors.GetPageAsync(dept, new DoctorFormViewModel()));
        }

        // ---------- ADD DOCTOR ----------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(Prefix = "NewDoctor")] DoctorFormViewModel model)
        {
            foreach (var error in await _doctors.ValidateNewDoctorAsync(model))
            {
                ModelState.AddModelError("NewDoctor." + error.Key, error.Value);
            }

            if (!ModelState.IsValid)
            {
                ViewData["ShowModal"] = "new";
                return View("Index", await _doctors.GetPageAsync(null, model));
            }

            TempData["Success"] = await _doctors.CreateAsync(model);
            return RedirectToAction(nameof(Index));
        }

        // ---------- EDIT SCHEDULE ----------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveSchedule(EditScheduleViewModel model)
        {
            var (ok, message) = await _doctors.SaveScheduleAsync(model);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index));
        }

        // ---------- AVAILABLE / UNAVAILABLE TOGGLE ----------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int id)
        {
            var (ok, message) = await _doctors.ToggleAsync(id);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index));
        }

        // ---------- DELETE (for a delete button, if Trayfalgar adds one) ----------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var (ok, message) = await _doctors.DeleteAsync(id);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index));
        }
    }
}