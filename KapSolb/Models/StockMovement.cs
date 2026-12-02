using System.ComponentModel.DataAnnotations;

namespace KapSolb.Models;

public class StockMovement
{
    [Key]
    public int MovementId { get; set; }

    public int MedicineId { get; set; }
    public Medicine? Medicine { get; set; }

    public int ChangeQty { get; set; }          // +200 restock, -30 pickup

    [Required, StringLength(60)]
    public string Reason { get; set; } = "";

    public int? AdminId { get; set; }
    public Admin? Admin { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}