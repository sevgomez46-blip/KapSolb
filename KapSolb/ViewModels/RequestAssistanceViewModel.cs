using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class RequestAssistanceViewModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Please choose an assistance type.")]
        public int ServiceId { get; set; }

        [Required(ErrorMessage = "Please enter the medicine or request details.")]
        [StringLength(300)]
        public string RequestDetails { get; set; } = "";

        [Required, StringLength(50)]
        public string ClaimMethod { get; set; } = "Pick-up at Health Center";

        [Required, DataType(DataType.Date)]
        public DateTime PreferredClaimDate { get; set; }

        // BE-15: one of the time slot options
        [Required(ErrorMessage = "Please choose a pickup time.")]
        public string PickupTime { get; set; } = "";

        // BE-16
        [StringLength(300)]
        public string? Notes { get; set; }

        [StringLength(100)]
        public string? PrescriptionRef { get; set; }

        // BE-13: "Self" or "Other"
        public string BookingFor { get; set; } = "Self";

        [StringLength(100)]
        public string? PatientName { get; set; }

        [StringLength(30)]
        public string? PatientRelationship { get; set; }

        // Shown read-only; always filled from the logged-in resident
        public string? ResidentName { get; set; }
        public string? BarangayHealthId { get; set; }
    }
}