using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    // Everything the Admin Profile page shows
    public class AdminProfileViewModel
    {
        public string FullName { get; set; } = "";
        public string Initials { get; set; } = "";
        public string IdNumber { get; set; } = "";
        public string Role { get; set; } = "";
        public string? PhotoUrl { get; set; }

        // Delete My Account is blocked when this is the only admin
        public int AdminCount { get; set; }
        public bool IsOnlyAdmin => AdminCount <= 1;

        public AdminProfileInfoInput Info { get; set; } = new();
        public AdminPasswordInput Security { get; set; } = new();
    }

    // "Personal & Contact Information" form
    public class AdminProfileInfoInput
    {
        [Required(ErrorMessage = "First name is required.")]
        [StringLength(50)]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = "";

        [Required(ErrorMessage = "Last name is required.")]
        [StringLength(50)]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = "";

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(100)]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Contact number is required.")]
        [StringLength(15)]
        [Display(Name = "Contact Number")]
        public string ContactNo { get; set; } = "";
    }

    // "Account Security" form
    public class AdminPasswordInput
    {
        [Required(ErrorMessage = "Enter your current password.")]
        [DataType(DataType.Password)]
        [Display(Name = "Current Password")]
        public string CurrentPassword { get; set; } = "";

        [Required(ErrorMessage = "Enter a new password.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Use at least 8 characters.")]
        [DataType(DataType.Password)]
        [Display(Name = "New Password")]
        public string NewPassword { get; set; } = "";

        [Required(ErrorMessage = "Re-enter the new password.")]
        [DataType(DataType.Password)]
        [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
        [Display(Name = "Confirm New Password")]
        public string ConfirmPassword { get; set; } = "";
    }
}