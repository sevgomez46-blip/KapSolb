using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    // New / edit announcement pop-up
    public class AnnouncementFormViewModel
    {
        public int? Id { get; set; }   // null = new

        [Required(ErrorMessage = "Enter the title.")]
        [StringLength(100)]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Choose a type.")]
        [StringLength(50)]
        public string Type { get; set; } = "Advisory";   // Advisory, Event, Urgent

        [Required(ErrorMessage = "Enter the message.")]
        [StringLength(1000)]
        public string Message { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Schedule { get; set; }

        [StringLength(100)]
        public string? Location { get; set; }

        [Display(Name = "Send SMS to residents")]
        public bool SendSms { get; set; }
    }
}