namespace KapSolb.ViewModels
{
    public class AppointmentsIndexViewModel
    {
        public BookAppointmentViewModel Book { get; set; } = new();
        public RequestAssistanceViewModel Request { get; set; } = new();
        public string ResidentName { get; set; } = "";
        public string BarangayHealthId { get; set; } = "";

        // Booking dropdown (no assistance services)
        public List<ServiceOptionViewModel> Services { get; set; } = new();

        // Request form dropdown (only "Medicine & Assistance")
        public List<ServiceOptionViewModel> AssistanceServices { get; set; } = new();

        public List<string> TimeSlotOptions { get; set; } = new()
        {
            "Morning (8:00 AM - 11:00 AM)",
            "Afternoon (1:00 PM - 4:00 PM)"
        };
        public List<string> ClaimMethodOptions { get; set; } = new()
        {
            "Pick-up at Health Center",
            "Authorized Representative",
            "BHW Home Delivery"
        };
    }
}