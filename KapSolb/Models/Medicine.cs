using System.ComponentModel.DataAnnotations;

namespace KapSolb.Models;

public class Medicine
{
    public int MedicineId { get; set; }

    [Required, StringLength(80)]
    public string Name { get; set; } = "";

    [Required, StringLength(40)]
    public string Category { get; set; } = "";

    [Range(0, 100000)]
    public int Quantity { get; set; }

    [StringLength(10)]
    public string Unit { get; set; } = "pcs";

    public DateTime ExpiryDate { get; set; }

    public int LowStockLevel { get; set; } = 100;

    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}