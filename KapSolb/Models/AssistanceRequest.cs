using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KapSolb.Models.Enums;

namespace KapSolb.Models;

public class AssistanceRequest
{
    [Key]
    public int RequestId { get; set; }

    [Required, StringLength(20)]
    public string Code { get; set; } = "";                 // REQ-2026-001

    public int UserId { get; set; }
    public User? User { get; set; }

    public int ServiceId { get; set; }
    public Service? Service { get; set; }

    [Required, StringLength(300)]
    public string Details { get; set; } = "";

    [Required, StringLength(50)]
    public string ClaimMethod { get; set; } = "Pick-up at Health Center";

    public DateTime ClaimDate { get; set; }

    public RequestStatus Status { get; set; } = RequestStatus.Pending;

    public int? HandledBy { get; set; }
    [ForeignKey(nameof(HandledBy))]
    public Admin? HandledByAdmin { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<RequestItem> Items { get; set; } = new List<RequestItem>();
}