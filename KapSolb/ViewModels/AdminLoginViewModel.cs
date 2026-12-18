using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class AdminLoginViewModel
    {
        [Required(ErrorMessage = "Enter your ID number.")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "ID number must be 8 digits.")]
        [Display(Name = "ID Number")]
        public string IdNumber { get; set; } = "";

        [Required(ErrorMessage = "Enter your e-mail or contact number.")]
        [Display(Name = "E-mail or Number")]
        public string Username { get; set; } = "";

        [Required(ErrorMessage = "Enter your password.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";
    }
}