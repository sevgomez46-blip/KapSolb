namespace KapSolb.ViewModels
{
    public class DoctorsViewModel
    {
        public List<DoctorCardViewModel> Doctors { get; set; } = new();
        public List<string> Departments { get; set; } = new();
        public string? Department { get; set; }

        // Same rule as the Dashboard: available, not on leave, and works today
        public int OnDutyCount { get; set; }

        public string TodayText { get; set; } = string.Empty;
        public DoctorFormViewModel NewDoctor { get; set; } = new();
    }
}