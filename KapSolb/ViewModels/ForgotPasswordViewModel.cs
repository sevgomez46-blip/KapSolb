using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "Enter your e-mail.")]
        [EmailAddress(ErrorMessage = "Enter a valid e-mail.")]
        [Display(Name = "E-mail")]
        public string Email { get; set; } = string.Empty;
    }
}