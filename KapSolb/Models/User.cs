using System.ComponentModel.DataAnnotations;

namespace KapSolb.Models;

public class User
{
    public int UserId { get; set; }

    [Required, StringLength(10)]
    public string BarangayHealthId { get; set; } = "";

    [Required, StringLength(50)]
    public string FirstName { get; set; } = "";

    [StringLength(50)]
    public string? MiddleName { get; set; }

    [Required, StringLength(50)]
    public string LastName { get; set; } = "";

    [Required, StringLength(150)]
    public string Address { get; set; } = "";

    [Required, EmailAddress, StringLength(100)]
    public string Email { get; set; } = "";

    [Required, StringLength(15)]
    public string ContactNo { get; set; } = "";

    [Required]
    public string PasswordHash { get; set; } = "";

    public DateTime? Birthdate { get; set; }

    [StringLength(10)]
    public string? Sex { get; set; }

    [StringLength(5)]
    public string? BloodType { get; set; }

    [StringLength(300)]
    public string? MedicalNotes { get; set; }

    [StringLength(80)]
    public string? EmergencyName { get; set; }

    [StringLength(30)]
    public string? EmergencyRelationship { get; set; }

    [StringLength(15)]
    public string? EmergencyContactNo { get; set; }

    // FE-33: Profile picture
    public byte[]? ProfilePicture { get; set; }

    [StringLength(50)]
    public string? ProfilePictureContentType { get; set; }

    public bool NotifyAppointments { get; set; } = true;
    public bool NotifyMedicine { get; set; } = true;
    public bool NotifyAdvisories { get; set; } = true;
    public bool NotifyTrivia { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<BmiRecord> BmiRecords { get; set; }
        = new List<BmiRecord>();

    public ICollection<CalorieRecord> CalorieRecords { get; set; }
        = new List<CalorieRecord>();

    public ICollection<TriviaScore> TriviaScores { get; set; }
        = new List<TriviaScore>();

    public ICollection<Appointment> Appointments { get; set; }
        = new List<Appointment>();

    public ICollection<AssistanceRequest> AssistanceRequests { get; set; }
        = new List<AssistanceRequest>();

    public ICollection<Notification> Notifications { get; set; }
        = new List<Notification>();
}