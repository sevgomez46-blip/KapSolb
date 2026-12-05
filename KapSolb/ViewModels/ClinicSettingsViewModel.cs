using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class ClinicSettingsViewModel
    {
        [Required(ErrorMessage = "Enter the clinic name.")]
        [StringLength(100)]
        public string ClinicName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter a contact e-mail.")]
        [EmailAddress(ErrorMessage = "Enter a valid e-mail.")]
        [StringLength(100)]
        public string ContactEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter the address.")]
        [StringLength(200)]
        public string Address { get; set; } = string.Empty;

        public bool SendReminders { get; set; } = true;
        public bool SmsAnnouncements { get; set; } = true;
        public bool RequireStaffConfirmation { get; set; } = true;

        [Range(15, 60)]
        public int DefaultDuration { get; set; } = 30;     // minutes

        [Required]
        public string DefaultRole { get; set; } = "Administrator";
    }
}