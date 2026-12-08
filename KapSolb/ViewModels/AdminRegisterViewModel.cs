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

        // Gmail rules: 6-30 characters before @gmail.com, only letters, numbers and dots,
        // no dot at the start or end, and no two dots in a row.
        [Required(ErrorMessage = "Enter your Gmail address.")]
        [StringLength(100)]
        [RegularExpression(@"^(?=[a-zA-Z0-9.]{6,30}@)[a-zA-Z0-9]+(\.[a-zA-Z0-9]+)*@gmail\.com$",
            ErrorMessage = "Use a valid Gmail address, e.g., juandelacruz@gmail.com.")]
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