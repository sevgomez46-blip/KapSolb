using KapSolb.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KapSolb.Controllers
{
    public class ClinicSettingsController : Controller
    {
        // TEMPORARY saved settings. The backend will replace this with the ClinicSetting table.
        private static ClinicSettingsViewModel _saved = new()
        {
            ClinicName = "KapSolb Barangay Health Center",
            ContactEmail = "healthcenter@kapsolb.ph",
            Address = "Purok 3, Barangay Sampaloc, Manila",
            SendReminders = true,
            SmsAnnouncements = true,
            RequireStaffConfirmation = true,
            DefaultDuration = 30,
            DefaultRole = "Administrator"
        };

        public static readonly Dictionary<int, string> Durations = new()
        {
            [15] = "15 minutes",
            [30] = "30 minutes",
            [45] = "45 minutes",
            [60] = "1 hour"
        };

        public static readonly List<string> Roles = new() { "Administrator", "Doctor", "Nurse", "Staff" };

        [HttpGet]
        public IActionResult Index()
        {
            return View(Copy(_saved));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Save(ClinicSettingsViewModel model)
        {
            if (!Durations.ContainsKey(model.DefaultDuration))
                ModelState.AddModelError(nameof(model.DefaultDuration), "Choose a duration.");
            if (!Roles.Contains(model.DefaultRole))
                ModelState.AddModelError(nameof(model.DefaultRole), "Choose a role.");

            if (!ModelState.IsValid)
                return View("Index", model);

            _saved = Copy(model);
            _saved.ClinicName = _saved.ClinicName.Trim();
            _saved.ContactEmail = _saved.ContactEmail.Trim();
            _saved.Address = _saved.Address.Trim();

            TempData["Saved"] = true;
            return RedirectToAction(nameof(Index));
        }

        private static ClinicSettingsViewModel Copy(ClinicSettingsViewModel s) => new()
        {
            ClinicName = s.ClinicName,
            ContactEmail = s.ContactEmail,
            Address = s.Address,
            SendReminders = s.SendReminders,
            SmsAnnouncements = s.SmsAnnouncements,
            RequireStaffConfirmation = s.RequireStaffConfirmation,
            DefaultDuration = s.DefaultDuration,
            DefaultRole = s.DefaultRole
        };
    }
}