using System.ComponentModel.DataAnnotations;

namespace KapSolb.Models;

public class PasswordReset
{
    [Key]
    public int ResetId { get; set; }

    public int AccountId { get; set; }

    [Required, StringLength(10)]
    public string AccountType { get; set; } = "User";      // "User" or "Admin"

    [Required, StringLength(100)]
    public string Code { get; set; } = "";

    public DateTime ExpiresAt { get; set; }

    public bool IsUsed { get; set; }
}