using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Enter your first name.")]
        [StringLength(50)]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [StringLength(50)]
        [Display(Name = "Middle Name")]
        public string? MiddleName { get; set; }

        [Required(ErrorMessage = "Enter your last name.")]
        [StringLength(50)]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your address.")]
        [StringLength(150)]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your Barangay Health ID.")]
        [RegularExpression(@"^\d{2}-\d{4}$", ErrorMessage = "Use the format 01-1234.")]
        [Display(Name = "Barangay Health ID Number")]
        public string BarangayHealthId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your e-mail.")]
        [EmailAddress(ErrorMessage = "Enter a valid e-mail.")]
        [StringLength(100)]
        [Display(Name = "E-mail")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your contact number.")]
        [RegularExpression(@"^09\d{9}$", ErrorMessage = "Use the format 09123456789.")]
        [Display(Name = "Contact number")]
        public string ContactNo { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter a password.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Re-enter your password.")]
        [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}