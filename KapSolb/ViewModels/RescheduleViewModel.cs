using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class RescheduleViewModel
    {
        [Required]
        public int Id { get; set; }

        [Required(ErrorMessage = "Choose a new date and time.")]
        public DateTime? NewSchedule { get; set; }
    }
}