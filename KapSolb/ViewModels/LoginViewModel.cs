using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Enter your e-mail or contact number.")]
        [Display(Name = "E-mail or Number")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your password.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}