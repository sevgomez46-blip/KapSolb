using System.ComponentModel.DataAnnotations;

namespace KapSolb.Models;

public class ClinicSetting
{
    // Shown when the admin has not saved these yet (same text the footer used before)
    public const string DefaultHours = "Mon – Sat: 8:00 AM – 5:00 PM";
    public const string DefaultContactNumber = "(02) 8765-4321";
    public const string DefaultEmergencyNumber = "0912-345-6789";

    [Key]
    public int SettingId { get; set; }

    [Required, StringLength(100)]
    public string ClinicName { get; set; } = "Barangay Health Center";

    [EmailAddress, StringLength(100)]
    public string? ContactEmail { get; set; }

    [StringLength(200)]
    public string? Address { get; set; }

    [StringLength(80)]
    public string? OperatingHours { get; set; }

    [StringLength(30)]
    public string? ContactNumber { get; set; }

    [StringLength(30)]
    public string? EmergencyNumber { get; set; }

    public bool SendReminders { get; set; } = true;
    public bool SmsAnnouncements { get; set; } = true;
    public bool RequireStaffConfirmation { get; set; } = true;
    public int DefaultAppointmentDuration { get; set; } = 30;
}