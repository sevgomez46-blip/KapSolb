using System.Security.Claims;
using KapSolb.Data;
using KapSolb.Services;
using KapSolb.Services.Interfaces;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = AuthenticationService.UserScheme)]
    public class SettingsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IAuthenticationService _auth;

        public SettingsController(ApplicationDbContext db, IAuthenticationService auth)
        {
            _db = db;
            _auth = auth;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // GET /Settings
        public async Task<IActionResult> Index()
        {
            var user = await _db.Users.FindAsync(CurrentUserId);
            if (user == null) return RedirectToAction("Login", "Account");

            var vm = new SettingsViewModel();
            vm.Email = user.Email;
            vm.BarangayHealthId = user.BarangayHealthId;
            vm.NotifyAppointments = user.NotifyAppointments;
            vm.NotifyMedicine = user.NotifyMedicine;
            vm.NotifyAdvisories = user.NotifyAdvisories;
            vm.NotifyTrivia = user.NotifyTrivia;

            return View(vm);
        }

        // POST /Settings/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors);
                TempData["Error"] = errors.First().ErrorMessage;
                return RedirectToAction(nameof(Index));
            }

            if (model.NewPassword == model.CurrentPassword)
            {
                TempData["Error"] = "New password must be different from the current one.";
                return RedirectToAction(nameof(Index));
            }

            // Reuses the login password check from AuthenticationService
            bool changed = await _auth.ChangeUserPasswordAsync(
                CurrentUserId, model.CurrentPassword, model.NewPassword);

            if (!changed)
            {
                TempData["Error"] = "Current password is incorrect.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = "Your password has been changed.";
            return RedirectToAction(nameof(Index));
        }

        // POST /Settings/SaveNotifications
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveNotifications(SettingsViewModel model)
        {
            var user = await _db.Users.FindAsync(CurrentUserId);
            if (user == null) return RedirectToAction("Login", "Account");

            user.NotifyAppointments = model.NotifyAppointments;
            user.NotifyMedicine = model.NotifyMedicine;
            user.NotifyAdvisories = model.NotifyAdvisories;
            user.NotifyTrivia = model.NotifyTrivia;

            await _db.SaveChangesAsync();

            TempData["Success"] = "Notification settings saved.";
            return RedirectToAction(nameof(Index));
        }

        // POST /Settings/ResetDefaults   (all notifications back on)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetDefaults()
        {
            var user = await _db.Users.FindAsync(CurrentUserId);
            if (user == null) return RedirectToAction("Login", "Account");

            user.NotifyAppointments = true;
            user.NotifyMedicine = true;
            user.NotifyAdvisories = true;
            user.NotifyTrivia = true;

            await _db.SaveChangesAsync();

            TempData["Success"] = "Settings were reset to default.";
            return RedirectToAction(nameof(Index));
        }
    }
}