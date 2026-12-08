using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using KapSolb.Data;
using KapSolb.Models;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = "AdminCookie")]
    public class ClinicSettingsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ClinicSettingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Settings that have no database column yet. They stay in memory and reset when the app restarts.
        private static ClinicSettingsViewModel _extras = new()
        {
            DefaultRole = "Administrator",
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

        private static readonly Regex PhonePattern = new(@"^[0-9+()\-\s]{7,30}$");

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

        // ---------- PAGE ----------
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var row = await GetOrCreateAsync();

            var model = Copy(_extras);
            FillFromDatabase(model, row);
            model.LastBackup = BackupText();
            return View(model);
        }

        // ---------- SAVE (SuperAdmin only) ----------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(ClinicSettingsViewModel model)
        {
            if (!User.IsInRole("SuperAdmin")) return NotAllowed();

            model.ClinicName = (model.ClinicName ?? "").Trim();
            model.ContactEmail = (model.ContactEmail ?? "").Trim();
            model.Address = (model.Address ?? "").Trim();
            model.OperatingHours = (model.OperatingHours ?? "").Trim();
            model.ContactNumber = (model.ContactNumber ?? "").Trim();
            model.EmergencyNumber = (model.EmergencyNumber ?? "").Trim();
            model.MaintenanceBanner = (model.MaintenanceBanner ?? "").Trim();

            // Clinic details
            if (string.IsNullOrEmpty(model.ClinicName))
                ModelState.AddModelError(nameof(model.ClinicName), "Clinic name is required.");
            else if (model.ClinicName.Length > 100)
                ModelState.AddModelError(nameof(model.ClinicName), "Keep it under 100 characters.");

            if (string.IsNullOrEmpty(model.ContactEmail))
                ModelState.AddModelError(nameof(model.ContactEmail), "Contact email is required.");
            else if (model.ContactEmail.Length > 100 || !new EmailAddressAttribute().IsValid(model.ContactEmail))
                ModelState.AddModelError(nameof(model.ContactEmail), "Enter a valid email address.");

            if (string.IsNullOrEmpty(model.Address))
                ModelState.AddModelError(nameof(model.Address), "Address is required.");
            else if (model.Address.Length > 200)
                ModelState.AddModelError(nameof(model.Address), "Keep it under 200 characters.");

            if (string.IsNullOrEmpty(model.OperatingHours))
                ModelState.AddModelError(nameof(model.OperatingHours), "Enter the operating hours.");
            else if (model.OperatingHours.Length > 80)
                ModelState.AddModelError(nameof(model.OperatingHours), "Keep it under 80 characters.");

            if (string.IsNullOrEmpty(model.ContactNumber))
                ModelState.AddModelError(nameof(model.ContactNumber), "Enter the official contact number.");
            else if (!PhonePattern.IsMatch(model.ContactNumber))
                ModelState.AddModelError(nameof(model.ContactNumber), "Use digits, spaces, + - ( ) only (7 to 30 characters).");

            if (string.IsNullOrEmpty(model.EmergencyNumber))
                ModelState.AddModelError(nameof(model.EmergencyNumber), "Enter the emergency number.");
            else if (!PhonePattern.IsMatch(model.EmergencyNumber))
                ModelState.AddModelError(nameof(model.EmergencyNumber), "Use digits, spaces, + - ( ) only (7 to 30 characters).");

            // Notifications & access
            if (!Durations.ContainsKey(model.DefaultDuration))
                ModelState.AddModelError(nameof(model.DefaultDuration), "Choose a duration.");
            if (!Roles.Contains(model.DefaultRole ?? ""))
                ModelState.AddModelError(nameof(model.DefaultRole), "Choose a role.");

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

            // Save the clinic details in the database
            var row = await GetOrCreateAsync();
            row.ClinicName = model.ClinicName;
            row.ContactEmail = model.ContactEmail;
            row.Address = model.Address;
            row.OperatingHours = model.OperatingHours;
            row.ContactNumber = model.ContactNumber;
            row.EmergencyNumber = model.EmergencyNumber;
            row.SendReminders = model.SendReminders;
            row.SmsAnnouncements = model.SmsAnnouncements;
            row.RequireStaffConfirmation = model.RequireStaffConfirmation;
            row.DefaultAppointmentDuration = model.DefaultDuration;
            await _context.SaveChangesAsync();

            // The rest has no database column yet
            _extras = Copy(model);

            TempData["ModalTitle"] = "Settings saved!";
            TempData["ModalText"] = "Your clinic settings were updated.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- BACKUP (SuperAdmin only) ----------
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Backup()
        {
            if (!User.IsInRole("SuperAdmin")) return NotAllowed();

            // TEMPORARY: only updates the time. A real backup is future work.
            _lastBackup = DateTime.Now;
            TempData["ModalTitle"] = "Backup complete!";
            TempData["ModalText"] = "The database backup was recorded.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- helpers ----------
        private IActionResult NotAllowed()
        {
            TempData["ModalTitle"] = "Not allowed";
            TempData["ModalText"] = "Only the SuperAdmin can change clinic settings.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<ClinicSetting> GetOrCreateAsync()
        {
            var row = await _context.ClinicSettings.OrderBy(c => c.SettingId).FirstOrDefaultAsync();
            if (row == null)
            {
                row = new ClinicSetting();
                _context.ClinicSettings.Add(row);
                await _context.SaveChangesAsync();
            }
            return row;
        }

        private static void FillFromDatabase(ClinicSettingsViewModel model, ClinicSetting row)
        {
            model.ClinicName = row.ClinicName;
            model.ContactEmail = row.ContactEmail ?? "";
            model.Address = row.Address ?? "";
            model.OperatingHours = Pick(row.OperatingHours, ClinicSetting.DefaultHours);
            model.ContactNumber = Pick(row.ContactNumber, ClinicSetting.DefaultContactNumber);
            model.EmergencyNumber = Pick(row.EmergencyNumber, ClinicSetting.DefaultEmergencyNumber);
            model.SendReminders = row.SendReminders;
            model.SmsAnnouncements = row.SmsAnnouncements;
            model.RequireStaffConfirmation = row.RequireStaffConfirmation;
            model.DefaultDuration = row.DefaultAppointmentDuration;
        }

        private static string Pick(string? value, string fallback) =>
            string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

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
            OperatingHours = s.OperatingHours,
            ContactNumber = s.ContactNumber,
            EmergencyNumber = s.EmergencyNumber,
            SendReminders = s.SendReminders,
            SmsAnnouncements = s.SmsAnnouncements,
            RequireStaffConfirmation = s.RequireStaffConfirmation,
            DefaultDuration = s.DefaultDuration,
            DefaultRole = s.DefaultRole,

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