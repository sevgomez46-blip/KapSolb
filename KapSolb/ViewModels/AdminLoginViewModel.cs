using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class AdminLoginViewModel
    {
        [Required(ErrorMessage = "Enter your username (e-mail or ID number).")]
        public string Username { get; set; } = "";

        [Required(ErrorMessage = "Enter your password.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        public bool RememberMe { get; set; }
    }
}