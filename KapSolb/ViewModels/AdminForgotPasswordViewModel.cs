using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class AdminForgotPasswordViewModel
    {
        [Required(ErrorMessage = "Enter your ID number.")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "ID number must be 8 digits.")]
        [Display(Name = "ID Number")]
        public string IdNumber { get; set; } = "";

        [Required(ErrorMessage = "Enter your e-mail.")]
        [EmailAddress(ErrorMessage = "Enter a valid e-mail.")]
        [StringLength(100)]
        [Display(Name = "E-mail")]
        public string Email { get; set; } = "";
    }
}