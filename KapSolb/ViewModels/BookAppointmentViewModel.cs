using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class BookAppointmentViewModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Please choose a service.")]
        public int ServiceId { get; set; }

        [Required, DataType(DataType.Date)]
        public DateTime PreferredDate { get; set; }

        [Required(ErrorMessage = "Please choose a time slot.")]
        public string TimeSlot { get; set; } = "";

        [StringLength(300)]
        public string? Notes { get; set; }

        [Required(ErrorMessage = "Please enter the patient's name.")]
        [StringLength(100)]
        public string? PatientName { get; set; }

        [Required(ErrorMessage = "Please enter the patient's Barangay Health ID.")]
        [StringLength(10)]
        public string? BarangayHealthId { get; set; }
    }
}