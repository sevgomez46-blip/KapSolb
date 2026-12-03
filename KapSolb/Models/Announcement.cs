using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KapSolb.Models;

public class Announcement
{
    public int AnnouncementId { get; set; }

    [Required, StringLength(100)]
    public string Title { get; set; } = "";

    [Required, StringLength(40)]
    public string Type { get; set; } = "Advisory";

    [Required]
    public string Message { get; set; } = "";

    [StringLength(80)]
    public string? Schedule { get; set; }

    [StringLength(80)]
    public string? Location { get; set; }

    public bool SendSms { get; set; }

    public int? PostedBy { get; set; }
    [ForeignKey(nameof(PostedBy))]
    public Admin? PostedByAdmin { get; set; }

    public DateTime PostedAt { get; set; } = DateTime.Now;
}