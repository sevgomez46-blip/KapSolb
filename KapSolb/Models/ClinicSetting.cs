using System.ComponentModel.DataAnnotations;

namespace KapSolb.Models;

public class ClinicSetting
{
    [Key]
    public int SettingId { get; set; }

    [Required, StringLength(100)]
    public string ClinicName { get; set; } = "Barangay Health Center";

    [EmailAddress, StringLength(100)]
    public string? ContactEmail { get; set; }

    [StringLength(200)]
    public string? Address { get; set; }

    public bool SendReminders { get; set; } = true;
    public bool SmsAnnouncements { get; set; } = true;
    public bool RequireStaffConfirmation { get; set; } = true;
    public int DefaultAppointmentDuration { get; set; } = 30;
}