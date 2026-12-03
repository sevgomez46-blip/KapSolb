using System.ComponentModel.DataAnnotations;
using KapSolb.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Models;

public class CalorieRecord
{
    [Key]
    public int CalorieId { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public int Age { get; set; }

    [Required, StringLength(10)]
    public string Sex { get; set; } = "";

    [Precision(6, 2)]
    public decimal Height { get; set; }

    [Precision(6, 2)]
    public decimal Weight { get; set; }

    [Precision(6, 2)]
    public decimal TargetWeight { get; set; }

    [Required, StringLength(10)]
    public string Unit { get; set; } = "Metric";

    public ActivityLevel ActivityLevel { get; set; }

    [Precision(4, 2)]
    public decimal ChangePerWeek { get; set; }

    public int DailyBurn { get; set; }
    public int DailyFoodGoal { get; set; }
    public int WeeksToGoal { get; set; }

    public DateTime RecordedAt { get; set; } = DateTime.Now;
}