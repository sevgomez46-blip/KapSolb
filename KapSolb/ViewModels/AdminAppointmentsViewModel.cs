namespace KapSolb.ViewModels
{
    public class AdminAppointmentsViewModel
    {
        public List<AppointmentCardViewModel> Appointments { get; set; } = new();

        public int PendingCount { get; set; }
        public int TodayCount { get; set; }
        public int ConfirmedCount { get; set; }
        public int RescheduledCount { get; set; }

        public string? Search { get; set; }
        public string? Status { get; set; }

        public NewAppointmentViewModel NewAppointment { get; set; } = new();
        public List<string> Services { get; set; } = new();
        public List<string> Doctors { get; set; } = new();
    }
}