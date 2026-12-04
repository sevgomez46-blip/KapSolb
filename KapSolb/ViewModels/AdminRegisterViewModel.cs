using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class AdminRegisterViewModel
    {
        [Required(ErrorMessage = "Enter your first name."), StringLength(50)]
        public string FirstName { get; set; } = "";

        [StringLength(50)]
        public string? MiddleName { get; set; }

        [Required(ErrorMessage = "Enter your last name."), StringLength(50)]
        public string LastName { get; set; } = "";

        [Required(ErrorMessage = "Enter your ID number.")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "ID number must be 8 digits.")]
        public string IdNumber { get; set; } = "";

        [Required(ErrorMessage = "Enter your e-mail.")]
        [EmailAddress(ErrorMessage = "Enter a valid e-mail."), StringLength(100)]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Enter your contact number.")]
        [RegularExpression(@"^09\d{9}$", ErrorMessage = "Use the format 09123456789.")]
        public string ContactNo { get; set; } = "";

        [Required(ErrorMessage = "Enter a password.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Re-enter your password.")]
        [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = "";
    }
}