using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class AdminForgotPasswordViewModel
    {
        [Required(ErrorMessage = "Enter your e-mail address.")]
        [EmailAddress(ErrorMessage = "Enter a valid e-mail address.")]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;
    }
}