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

    // Frontend booking fields
    [StringLength(10)]
    public string? PatientType { get; set; }

    [StringLength(50)]
    public string? Relationship { get; set; }

    // Backend booking fields
    [StringLength(10)]
    public string? BookingFor { get; set; }

    [StringLength(50)]
    public string? PatientRelationship { get; set; }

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

    [StringLength(300)]
    public string? StatusReason { get; set; }

    // Hide from resident history without deleting clinic records
    public bool HiddenByResident { get; set; }

    public int? ApprovedBy { get; set; }

    [ForeignKey(nameof(ApprovedBy))]
    public Admin? ApprovedByAdmin { get; set; }

    public DateTime? CheckedInAt { get; set; }
    public DateTime? ServedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}