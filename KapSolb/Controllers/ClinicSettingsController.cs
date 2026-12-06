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
            DefaultRole = "Administrator",

            TriviaTopics = new() { "Dengue Prevention & Sanitation", "Handwashing & Hygiene", "Nutrition for Kids" },
            SelectedTriviaTopic = "Dengue Prevention & Sanitation",
            AdminStaff = new()
            {
                new() { Name = "Merry Magdaline V. Reodique", Role = "Head Admin", Active = true },
                new() { Name = "J. Gomez", Role = "Backend Staff", Active = true },
                new() { Name = "J. Lucernas", Role = "Clinic Staff", Active = true }
            },

            SmsEmailAlerts = true,
            LowStockAlerts = true,
            AlertPriority = "Warnings & Critical Only",
            MaintenanceMode = false,
            MaintenanceBanner = "Clinic system undergoing scheduled maintenance. Walk-in emergencies remain open.",
            MaintenanceStart = new DateTime(2026, 11, 27, 21, 0, 0),
            MaintenanceEnd = new DateTime(2026, 11, 28, 5, 0, 0),

            BookingNotice = 24,
            BookingNoticeUnit = "hours",
            MaxDailyAppointments = 30,
            LowStockLevel = 20,
            AutoApprove = true
        };

        private static DateTime? _lastBackup = DateTime.Today.AddHours(8);

        public static readonly Dictionary<int, string> Durations = new()
        {
            [15] = "15 minutes",
            [30] = "30 minutes",
            [45] = "45 minutes",
            [60] = "1 hour"
        };

        public static readonly List<string> Roles = new() { "Administrator", "Doctor", "Nurse", "Staff" };
        public static readonly List<string> AlertPriorities = new() { "All Alerts", "Warnings & Critical Only", "Critical Only" };
        public static readonly List<string> NoticeUnits = new() { "hours", "days" };

        [HttpGet]
        public IActionResult Index()
        {
            var model = Copy(_saved);
            model.LastBackup = BackupText();
            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Save(ClinicSettingsViewModel model)
        {
            model.ClinicName = (model.ClinicName ?? "").Trim();
            model.ContactEmail = (model.ContactEmail ?? "").Trim();
            model.Address = (model.Address ?? "").Trim();
            model.MaintenanceBanner = (model.MaintenanceBanner ?? "").Trim();

            if (string.IsNullOrEmpty(model.ClinicName))
                ModelState.AddModelError(nameof(model.ClinicName), "Clinic name is required.");
            if (string.IsNullOrEmpty(model.ContactEmail))
                ModelState.AddModelError(nameof(model.ContactEmail), "Contact email is required.");
            if (string.IsNullOrEmpty(model.Address))
                ModelState.AddModelError(nameof(model.Address), "Address is required.");

            if (!Durations.ContainsKey(model.DefaultDuration))
                ModelState.AddModelError(nameof(model.DefaultDuration), "Choose a duration.");
            if (!Roles.Contains(model.DefaultRole ?? ""))
                ModelState.AddModelError(nameof(model.DefaultRole), "Choose a role.");

            // Trivia topics
            model.TriviaTopics = (model.TriviaTopics ?? new())
                .Select(t => (t ?? "").Trim())
                .Where(t => t.Length > 0)
                .Distinct()
                .ToList();
            if (model.TriviaTopics.Count == 0)
                ModelState.AddModelError(nameof(model.TriviaTopics), "Add at least one trivia topic.");
            if (!model.TriviaTopics.Contains(model.SelectedTriviaTopic ?? ""))
            {
                model.SelectedTriviaTopic = model.TriviaTopics.FirstOrDefault() ?? "";
                ModelState.Remove(nameof(model.SelectedTriviaTopic));
            }

            // Admin staff
            model.AdminStaff = (model.AdminStaff ?? new())
                .Where(s => !string.IsNullOrWhiteSpace(s.Name))
                .Select(s => new SettingsStaffItem { Name = s.Name.Trim(), Role = (s.Role ?? "").Trim(), Active = s.Active })
                .ToList();

            // Alerts & maintenance
            if (!AlertPriorities.Contains(model.AlertPriority ?? ""))
                ModelState.AddModelError(nameof(model.AlertPriority), "Choose an alert priority.");
            if (model.MaintenanceStart.HasValue && model.MaintenanceEnd.HasValue
                && model.MaintenanceEnd <= model.MaintenanceStart)
                ModelState.AddModelError(nameof(model.MaintenanceEnd), "End must be after the start.");

            // Booking & stock rules
            if (model.BookingNotice < 1 || model.BookingNotice > 720)
                ModelState.AddModelError(nameof(model.BookingNotice), "Enter 1 to 720.");
            if (!NoticeUnits.Contains(model.BookingNoticeUnit ?? ""))
                ModelState.AddModelError(nameof(model.BookingNoticeUnit), "Choose hours or days.");
            if (model.MaxDailyAppointments < 1 || model.MaxDailyAppointments > 500)
                ModelState.AddModelError(nameof(model.MaxDailyAppointments), "Enter 1 to 500.");
            if (model.LowStockLevel < 1 || model.LowStockLevel > 100)
                ModelState.AddModelError(nameof(model.LowStockLevel), "Enter 1 to 100.");

            if (!ModelState.IsValid)
            {
                model.LastBackup = BackupText();
                return View("Index", model);
            }

            _saved = Copy(model);
            TempData["ModalTitle"] = "Settings saved!";
            TempData["ModalText"] = "Your clinic settings were updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Backup()
        {
            // TEMPORARY: only updates the time. The backend will run the real backup.
            _lastBackup = DateTime.Now;
            TempData["ModalTitle"] = "Backup complete!";
            TempData["ModalText"] = "The database backup was recorded.";
            return RedirectToAction(nameof(Index));
        }

        private static string BackupText()
        {
            if (!_lastBackup.HasValue) return "Never";
            var d = _lastBackup.Value;
            var day = d.Date == DateTime.Today ? "Today" : d.ToString("MMM d, yyyy");
            return $"{day}, {d:hh:mm tt}";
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
            DefaultRole = s.DefaultRole,

            TriviaTopics = new List<string>(s.TriviaTopics),
            SelectedTriviaTopic = s.SelectedTriviaTopic,
            AdminStaff = s.AdminStaff
                .Select(x => new SettingsStaffItem { Name = x.Name, Role = x.Role, Active = x.Active })
                .ToList(),

            SmsEmailAlerts = s.SmsEmailAlerts,
            LowStockAlerts = s.LowStockAlerts,
            AlertPriority = s.AlertPriority,
            MaintenanceMode = s.MaintenanceMode,
            MaintenanceBanner = s.MaintenanceBanner,
            MaintenanceStart = s.MaintenanceStart,
            MaintenanceEnd = s.MaintenanceEnd,

            BookingNotice = s.BookingNotice,
            BookingNoticeUnit = s.BookingNoticeUnit,
            MaxDailyAppointments = s.MaxDailyAppointments,
            LowStockLevel = s.LowStockLevel,
            AutoApprove = s.AutoApprove
        };
    }
}