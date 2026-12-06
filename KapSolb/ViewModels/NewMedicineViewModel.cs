using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class NewMedicineViewModel
    {
        [Required(ErrorMessage = "Enter the medicine name.")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Choose a category.")]
        public string Category { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter the quantity.")]
        [Range(0, 100000, ErrorMessage = "Quantity must be 0 or more.")]
        public int? Quantity { get; set; }

        [Required(ErrorMessage = "Choose the expiry date.")]
        [DataType(DataType.Date)]
        public DateTime? ExpiryDate { get; set; }
    }
}