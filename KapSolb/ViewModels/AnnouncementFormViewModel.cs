using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class AnnouncementFormViewModel
    {
        public int? Id { get; set; }   // empty = new, filled = edit

        [Required(ErrorMessage = "Enter a title.")]
        [StringLength(100)]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Choose a type.")]
        public string Type { get; set; } = "Advisory";

        [Required(ErrorMessage = "Write the announcement.")]
        [StringLength(500)]
        public string Message { get; set; } = string.Empty;

        public bool SendSms { get; set; } = true;
    }
}