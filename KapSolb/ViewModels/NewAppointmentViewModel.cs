using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class NewAppointmentViewModel
    {
        [Required(ErrorMessage = "Enter the patient's name.")]
        [StringLength(100)]
        public string PatientName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Choose a service.")]
        public string Service { get; set; } = string.Empty;

        [Required(ErrorMessage = "Choose a doctor.")]
        public string Doctor { get; set; } = string.Empty;

        [Required(ErrorMessage = "Choose a date and time.")]
        public DateTime? ScheduledAt { get; set; }

        public bool SendSmsReminder { get; set; } = true;
    }
}