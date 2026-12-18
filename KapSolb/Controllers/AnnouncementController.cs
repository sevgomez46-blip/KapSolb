using System.Security.Claims;
using KapSolb.Services.Interfaces;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = "AdminCookie")]
    public class AnnouncementController : Controller
    {
        private readonly IAnnouncementService _announcements;

        public AnnouncementController(IAnnouncementService announcements)
        {
            _announcements = announcements;
        }

        private int CurrentAdminId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // ---------- PAGE ----------
        // create=true (e.g., from the Dashboard "+ Create new") opens the New Announcement pop-up
        [HttpGet]
        public async Task<IActionResult> Index(string? search, string? type, bool create = false)
        {
            if (create) ViewData["ShowModal"] = "form";
            return View(await _announcements.GetPageAsync(search, type, new AnnouncementFormViewModel()));
        }

        // ---------- ONE ANNOUNCEMENT AS JSON (optional) ----------
        [HttpGet]
        public async Task<IActionResult> Get(int id)
        {
            var form = await _announcements.GetFormAsync(id);
            if (form == null) return NotFound();
            return Json(form);
        }

        // ---------- NEW OR EDIT (her form posts here; empty Id = new) ----------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Save([Bind(Prefix = "Form")] AnnouncementFormViewModel model)
        {
            var isNew = model.Id is null or 0;

            if (!ModelState.IsValid)
            {
                // Her page re-opens the pop-up when ShowModal = "form"
                ViewData["ShowModal"] = "form";
                return View("Index", await _announcements.GetPageAsync(null, null, model));
            }

            if (isNew)
            {
                TempData["Success"] = await _announcements.CreateAsync(model, CurrentAdminId);
            }
            else
            {
                var (ok, message) = await _announcements.UpdateAsync(model);
                TempData[ok ? "Success" : "Error"] = message;
            }

            return RedirectToAction(nameof(Index));
        }

        // ---------- DELETE ----------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var (ok, message) = await _announcements.DeleteAsync(id);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index));
        }
    }
}