namespace KapSolb.ViewModels
{
    public class AppointmentDetailsViewModel
    {
        public string Code { get; set; } = "";
        public string ServiceCategory { get; set; } = "";
        public string SpecificService { get; set; } = "";
        public string Name { get; set; } = "";
        public string BarangayHealthId { get; set; } = "";
        public DateTime Date { get; set; }
        public string? TimeSlot { get; set; }
        public string? Details { get; set; }
        public string Location { get; set; } = "Barangay Health Center";
        public string Status { get; set; } = "";
    }
}