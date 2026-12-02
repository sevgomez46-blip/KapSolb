using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Models;

public class BmiRecord
{
    [Key]
    public int BmiId { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    [Precision(6, 2)]
    public decimal Height { get; set; }                    // cm or inches

    [Precision(6, 2)]
    public decimal Weight { get; set; }                    // kg or lb

    [Required, StringLength(10)]
    public string Unit { get; set; } = "Metric";

    [Precision(5, 2)]
    public decimal BmiValue { get; set; }

    [Required, StringLength(20)]
    public string Status { get; set; } = "";

    public DateTime RecordedAt { get; set; } = DateTime.Now;
}