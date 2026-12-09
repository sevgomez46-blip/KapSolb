using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class BookAppointmentViewModel
    {
        [Range(1, int.MaxValue,
            ErrorMessage = "Please choose a service.")]
        public int ServiceId { get; set; }

        [Required, DataType(DataType.Date)]
        public DateTime PreferredDate { get; set; }

        [Required(ErrorMessage = "Please choose a time slot.")]
        [StringLength(40)]
        public string TimeSlot { get; set; } = "";

        [StringLength(300)]
        public string? Notes { get; set; }

        [Required(ErrorMessage =
            "Please select who the appointment is for.")]
        [RegularExpression("^(Self|Other)$")]
        public string PatientType { get; set; } = "Self";

        [Required(ErrorMessage =
            "Please enter the patient's name.")]
        [StringLength(100)]
        public string? PatientName { get; set; }

        [StringLength(50)]
        public string? Relationship { get; set; }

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
    }
}