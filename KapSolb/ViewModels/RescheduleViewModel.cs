using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class RescheduleViewModel
    {
        [Required]
        public int Id { get; set; }

        [Required(ErrorMessage = "Choose a new date.")]
        public DateTime? NewDate { get; set; }

        [Required(ErrorMessage = "Choose a time slot.")]
        public string TimeSlot { get; set; } = string.Empty;

        [Required(ErrorMessage = "Write a reason for the patient.")]
        [StringLength(300)]
        public string Reason { get; set; } = string.Empty;
    }
}