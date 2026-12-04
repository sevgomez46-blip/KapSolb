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

        // Shown read-only; always filled from the logged-in resident
        public string? PatientName { get; set; }
        public string? BarangayHealthId { get; set; }
    }
}