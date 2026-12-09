using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KapSolb.Models.Enums;

namespace KapSolb.Models;

public class Appointment
{
    public int AppointmentId { get; set; }

    [Required, StringLength(20)]
    public string Code { get; set; } = "";

    public int UserId { get; set; }
    public User? User { get; set; }

    [Required, StringLength(100)]
    public string PatientName { get; set; } = "";

    [StringLength(10)]
    public string? PatientBarangayHealthId { get; set; }

    // FE-20: Self or Other
    [StringLength(10)]
    public string? PatientType { get; set; }

    // FE-21: Relationship to the account owner
    [StringLength(50)]
    public string? Relationship { get; set; }

    [Required, StringLength(15)]
    public string ContactNo { get; set; } = "";

    public int ServiceId { get; set; }
    public Service? Service { get; set; }

    public int? DoctorId { get; set; }
    public Doctor? Doctor { get; set; }

    public DateTime AppointmentDate { get; set; }

    [Required, StringLength(40)]
    public string TimeSlot { get; set; } = "";

    public int DurationMinutes { get; set; } = 30;

    [StringLength(300)]
    public string? Notes { get; set; }

    public AppointmentStatus Status { get; set; }
        = AppointmentStatus.Pending;

    // Reason the clinic gave when it rescheduled or cancelled
    [StringLength(300)]
    public string? StatusReason { get; set; }

    public int? ApprovedBy { get; set; }

    [ForeignKey(nameof(ApprovedBy))]
    public Admin? ApprovedByAdmin { get; set; }

    public DateTime? CheckedInAt { get; set; }
    public DateTime? ServedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}