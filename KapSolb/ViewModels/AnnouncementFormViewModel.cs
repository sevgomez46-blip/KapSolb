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
        [StringLength(40)]
        public string Type { get; set; } = "Advisory";   // Advisory, Event, Urgent

        [Required(ErrorMessage = "Enter the message.")]
        [StringLength(1000)]
        public string Message { get; set; } = string.Empty;

        // Max 80 = same size as the database column
        [StringLength(80, ErrorMessage = "Keep it under 80 characters.")]
        [Display(Name = "When (Schedule)")]
        public string? Schedule { get; set; }

        [StringLength(80, ErrorMessage = "Keep it under 80 characters.")]
        [Display(Name = "Where (Location)")]
        public string? Location { get; set; }

        [Display(Name = "Send SMS to residents")]
        public bool SendSms { get; set; }
    }
}