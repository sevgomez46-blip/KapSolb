using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class RequestAssistanceViewModel
    {
        [Range(1, int.MaxValue,
            ErrorMessage = "Please choose an assistance type.")]
        public int ServiceId { get; set; }

        [Required(ErrorMessage = "Please enter the medicine or request details.")]
        [StringLength(300)]
        public string RequestDetails { get; set; } = "";

        [Required, StringLength(50)]
        public string ClaimMethod { get; set; }
            = "Pick-up at Health Center";

        [Required, DataType(DataType.Date)]
        public DateTime PreferredClaimDate { get; set; }

        [Required(ErrorMessage = "Please select a pickup time.")]
        [StringLength(40)]
        public string PickupTimeSlot { get; set; } = "";

        [StringLength(300)]
        public string? Notes { get; set; }

        [Required]
        [RegularExpression("^(Self|Other)$")]
        public string PatientType { get; set; } = "Self";

        [StringLength(100)]
        public string? PatientName { get; set; }

        [StringLength(50)]
        public string? Relationship { get; set; }

        public string? ResidentName { get; set; }

        public string? BarangayHealthId { get; set; }
    }
}