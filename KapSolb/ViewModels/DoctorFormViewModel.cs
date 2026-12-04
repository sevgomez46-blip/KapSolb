using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    public class DoctorFormViewModel
    {
        [Required(ErrorMessage = "Enter the doctor's full name.")]
        [StringLength(80)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Choose a department.")]
        public string Department { get; set; } = "General Medicine";

        [Required(ErrorMessage = "Enter the schedule hours.")]
        [StringLength(40)]
        public string Hours { get; set; } = string.Empty;

        public bool IsAvailable { get; set; } = true;
    }
}