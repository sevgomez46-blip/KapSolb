using System.ComponentModel.DataAnnotations;
using KapSolb.Models.Enums;

namespace KapSolb.Models;

public class Notification
{
    public int NotificationId { get; set; }

    public int UserId { get; set; }
    // public User? User { get; set; }   // <-- uncomment AFTER Gomez's User.cs is pulled

    public NotificationType Type { get; set; }

    [Required, StringLength(100)]
    public string Title { get; set; } = "";

    [Required, StringLength(300)]
    public string Message { get; set; } = "";

    public int? ReferenceId { get; set; }

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}