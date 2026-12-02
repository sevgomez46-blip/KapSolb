using System.ComponentModel.DataAnnotations;
using KapSolb.Models.Enums;

namespace KapSolb.Models;

public class Admin
{
    public int AdminId { get; set; }

    [Required, StringLength(20)]
    public string IdNumber { get; set; } = "";

    [Required, StringLength(50)]
    public string FirstName { get; set; } = "";

    [StringLength(50)]
    public string? MiddleName { get; set; }

    [Required, StringLength(50)]
    public string LastName { get; set; } = "";

    [Required, EmailAddress, StringLength(100)]
    public string Email { get; set; } = "";

    [Required, StringLength(15)]
    public string ContactNo { get; set; } = "";

    [Required]
    public string PasswordHash { get; set; } = "";

    public AdminRole Role { get; set; } = AdminRole.Staff;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}