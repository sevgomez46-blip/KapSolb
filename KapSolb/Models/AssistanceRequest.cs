using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KapSolb.Models.Enums;

namespace KapSolb.Models;

public class AssistanceRequest
{
    [Key]
    public int RequestId { get; set; }

    [Required, StringLength(20)]
    public string Code { get; set; } = "";

    public int UserId { get; set; }
    public User? User { get; set; }

    public int ServiceId { get; set; }
    public Service? Service { get; set; }

    [Required, StringLength(300)]
    public string Details { get; set; } = "";

    [Required, StringLength(50)]
    public string ClaimMethod { get; set; }
        = "Pick-up at Health Center";

    public DateTime ClaimDate { get; set; }

    // FE-24: Preferred pickup time
    [StringLength(40)]
    public string? PickupTimeSlot { get; set; }

    // FE-25: Additional notes or prescription reference
    [StringLength(300)]
    public string? Notes { get; set; }

    // Self or Other Person
    [StringLength(10)]
    public string? PatientType { get; set; }

    [StringLength(100)]
    public string? PatientName { get; set; }

    [StringLength(50)]
    public string? Relationship { get; set; }

    [StringLength(10)]
    public string? AccountBarangayHealthId { get; set; }

    public RequestStatus Status { get; set; }
        = RequestStatus.Pending;

    public int? HandledBy { get; set; }

    [ForeignKey(nameof(HandledBy))]
    public Admin? HandledByAdmin { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<RequestItem> Items { get; set; }
        = new List<RequestItem>();
}