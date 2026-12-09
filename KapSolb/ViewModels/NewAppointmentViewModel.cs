using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    // Admin "New Appointment" form (same fields as the resident booking)
    public class NewAppointmentViewModel
    {
        [Required(ErrorMessage = "Choose a service category.")]
        public string Category { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Choose a specific service.")]
        public int ServiceId { get; set; }

        [Required(ErrorMessage = "Choose a date.")]
        [DataType(DataType.Date)]
        public DateTime? Date { get; set; }

        [Required(ErrorMessage = "Choose a time slot.")]
        public string TimeSlot { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter the patient's name.")]
        [StringLength(100)]
        public string PatientName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter the resident's Barangay Health ID.")]
        [StringLength(10)]
        public string BarangayHealthId { get; set; } = string.Empty;

        // Optional: shows the doctor's room on the appointment
        public int? DoctorId { get; set; }

        [StringLength(300)]
        public string? Notes { get; set; }

        public bool SendEmail { get; set; } = true;
    }
}