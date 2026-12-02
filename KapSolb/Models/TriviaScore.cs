using System.ComponentModel.DataAnnotations;

namespace KapSolb.Models;

public class TriviaScore
{
    [Key]
    public int ScoreId { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public int Score { get; set; }

    public DateTime PlayedAt { get; set; } = DateTime.Now;
}