using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    // GET /Settings + POST /Settings/SaveNotifications
    public class SettingsViewModel
    {
        // Account & Security box (read-only)
        public string Email { get; set; } = "";
        public string BarangayHealthId { get; set; } = "";

        // Notification Preferences
        public bool NotifyAppointments { get; set; }
        public bool NotifyMedicine { get; set; }
        public bool NotifyAdvisories { get; set; }
        public bool NotifyTrivia { get; set; }
    }

    // POST /Settings/ChangePassword
    public class ChangePasswordViewModel
    {
        [Required(ErrorMessage = "Enter your current password.")]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = "";

        [Required(ErrorMessage = "Enter a new password.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "New password must be at least 8 characters.")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = "";

        [Required(ErrorMessage = "Please confirm your new password.")]
        [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = "";
    }
}