using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class StockUpdateViewModel
    {
        [Required(ErrorMessage = "Choose a medicine.")]
        public int? MedicineId { get; set; }

        [Required(ErrorMessage = "Enter the new quantity.")]
        [Range(0, 100000, ErrorMessage = "Quantity must be 0 or more.")]
        public int? Quantity { get; set; }

        [Required(ErrorMessage = "Enter the expiry date.")]
        [DataType(DataType.Date)]
        public DateTime? ExpiryDate { get; set; }
    }
}