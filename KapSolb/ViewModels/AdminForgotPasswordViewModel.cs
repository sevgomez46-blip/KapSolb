using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class AdminForgotPasswordViewModel
    {
        [Required(ErrorMessage = "Enter your ID number.")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "ID number must be 8 digits.")]
        [Display(Name = "ID Number")]
        public string IdNumber { get; set; } = "";

        [Required(ErrorMessage = "Enter your contact number.")]
        [RegularExpression(@"^09\d{9}$", ErrorMessage = "Use the format 09123456789.")]
        [Display(Name = "Contact Number")]
        public string ContactNo { get; set; } = "";
    }
}