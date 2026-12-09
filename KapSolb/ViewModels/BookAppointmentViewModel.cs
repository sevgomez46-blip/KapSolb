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

        // BE-12/13: "Self" or "Other"
        public string BookingFor { get; set; } = "Self";

        // Only typed for "Other". For "Self" the server uses the account name.
        [StringLength(100)]
        public string? PatientName { get; set; }

        // Only for "Other", e.g. Child, Parent, Spouse
        [StringLength(30)]
        public string? PatientRelationship { get; set; }

        // Shown read-only. The server always uses the logged-in account's ID (BE-12).
        public string? BarangayHealthId { get; set; }
    }
}