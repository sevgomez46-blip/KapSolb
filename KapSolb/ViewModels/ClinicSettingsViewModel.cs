namespace KapSolb.ViewModels
{
    // One admin account shown in the "Admin Access" card (read-only, from the database)
    public class SettingsStaffItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string IdNumber { get; set; } = "";
        public string Email { get; set; } = "";
    }

    public class ClinicSettingsViewModel
    {
        // Clinic details (saved in the database)
        public string ClinicName { get; set; } = "";
        public string ContactEmail { get; set; } = "";
        public string Address { get; set; } = "";
        public string OperatingHours { get; set; } = "";
        public string ContactNumber { get; set; } = "";
        public string EmergencyNumber { get; set; } = "";

        // Notifications & access
        public bool SendReminders { get; set; }
        public bool SmsAnnouncements { get; set; }
        public bool RequireStaffConfirmation { get; set; }
        public int DefaultDuration { get; set; } = 30;

        // Admin Access (loaded from the Admins table, not saved from the form)
        public List<SettingsStaffItem> AdminStaff { get; set; } = new();
        public int CurrentAdminId { get; set; }   // the admin using the page (can't delete themselves here)

        // Notifications, Alerts & Maintenance
        public bool SmsEmailAlerts { get; set; }
        public bool LowStockAlerts { get; set; }
        public string AlertPriority { get; set; } = "Warnings & Critical Only";
        public bool MaintenanceMode { get; set; }
        public string? MaintenanceBanner { get; set; }
        public DateTime? MaintenanceStart { get; set; }
        public DateTime? MaintenanceEnd { get; set; }
        public string? LastBackup { get; set; }

        // Booking & Stock Rules
        public int BookingNotice { get; set; } = 24;
        public string BookingNoticeUnit { get; set; } = "hours";
        public int MaxDailyAppointments { get; set; } = 30;
        public int LowStockLevel { get; set; } = 20;
        public bool AutoApprove { get; set; } = true;
    }
}