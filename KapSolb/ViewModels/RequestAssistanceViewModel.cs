using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class RequestAssistanceViewModel
    {
        [Range(1, int.MaxValue,
            ErrorMessage = "Please choose an assistance type.")]
        public int ServiceId { get; set; }

        [Required(ErrorMessage =
            "Please enter your request details.")]
        [StringLength(300)]
        public string RequestDetails { get; set; } = "";

        [Required]
        [StringLength(50)]
        public string ClaimMethod { get; set; }
            = "Pick-up at Health Center";

        [Required, DataType(DataType.Date)]
        public DateTime PreferredClaimDate { get; set; }

        [Required(ErrorMessage =
            "Please choose a pickup time.")]
        [StringLength(40)]
        public string PickupTimeSlot { get; set; } = "";

        [StringLength(300)]
        public string? Notes { get; set; }

        [StringLength(100)]
        public string? PrescriptionRef { get; set; }

        [Required(ErrorMessage =
            "Please select Self or Other Person.")]
        [RegularExpression("^(Self|Other)$")]
        public string PatientType { get; set; } = "Self";

        [Required(ErrorMessage =
            "Please enter the patient's name.")]
        [StringLength(100)]
        public string? PatientName { get; set; }

        [StringLength(50)]
        public string? Relationship { get; set; }

        public string? ResidentName { get; set; }

        [StringLength(10)]
        public string? BarangayHealthId { get; set; }

        // Compatibility with backend naming

        public string BookingFor
        {
            get => PatientType;
            set => PatientType = value;
        }

        public string? PatientRelationship
        {
            get => Relationship;
            set => Relationship = value;
        }

        public string? PickupTime
        {
            get => PickupTimeSlot;
            set => PickupTimeSlot = value ?? "";
        }
    }
}