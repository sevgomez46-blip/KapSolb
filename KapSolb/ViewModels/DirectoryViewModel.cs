namespace KapSolb.ViewModels
{
    public class DirectoryViewModel
    {
        public string ClinicHours { get; set; } = "Mon–Sat: 8:00 AM – 5:00 PM";
        public List<(string Doctor, string Specialty, string Days)> Doctors { get; set; } = new();
        public List<(string Label, string Number)> Hotlines { get; set; } = new();
        public List<(string Area, string Bhw)> BhwAssignments { get; set; } = new();
    }
}