using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    // GET /Profile (read-only page)
    public class ProfileViewModel
    {
        public string FullName { get; set; } = "";
        public string BarangayHealthId { get; set; } = "";
        public string Email { get; set; } = "";
        public string ContactNo { get; set; } = "";
        public string Address { get; set; } = "";
        public DateTime? Birthdate { get; set; }
        public int? Age { get; set; }
        public string? Sex { get; set; }
        public string? BloodType { get; set; }
        public string? MedicalNotes { get; set; }
        public string? EmergencyName { get; set; }
        public string? EmergencyRelationship { get; set; }
        public string? EmergencyContactNo { get; set; }
        public DateTime MemberSince { get; set; }
    }

    // GET + POST /Profile/Edit
    public class EditProfileViewModel
    {
        // Personal
        [Required, StringLength(50)]
        public string FirstName { get; set; } = "";

        [StringLength(50)]
        public string? MiddleName { get; set; }

        [Required, StringLength(50)]
        public string LastName { get; set; } = "";

        [Required, StringLength(150)]
        public string Address { get; set; } = "";

        [Required, EmailAddress, StringLength(100)]
        public string Email { get; set; } = "";

        [Required, StringLength(15)]
        public string ContactNo { get; set; } = "";

        [DataType(DataType.Date)]
        public DateTime? Birthdate { get; set; }

        [StringLength(10)]
        public string? Sex { get; set; }

        // Medical
        [StringLength(5)]
        public string? BloodType { get; set; }

        [StringLength(300)]
        public string? MedicalNotes { get; set; }

        // Emergency contact
        [StringLength(80)]
        public string? EmergencyName { get; set; }

        [StringLength(30)]
        public string? EmergencyRelationship { get; set; }

        [StringLength(15)]
        public string? EmergencyContactNo { get; set; }

        // Shown read-only (cannot be changed)
        public string? BarangayHealthId { get; set; }
    }

    // POST /Profile/Delete
    public class DeleteAccountViewModel
    {
        [Required(ErrorMessage = "Please enter your password to confirm.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";
    }
}