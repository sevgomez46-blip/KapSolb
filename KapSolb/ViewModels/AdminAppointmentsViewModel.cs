namespace KapSolb.ViewModels
{
    public class AdminAppointmentsViewModel
    {
        public List<AppointmentCardViewModel> Appointments { get; set; } = new();

        public int PendingCount { get; set; }
        public int TodayCount { get; set; }
        public int ConfirmedCount { get; set; }
        public int RescheduledCount { get; set; }
        public int CancelledCount { get; set; }

        public string? Search { get; set; }

        // null = upcoming (Pending, Confirmed, Rescheduled); or "Today", "Pending", "Confirmed", "Rescheduled", "Cancelled", "Completed"
        public string? Status { get; set; }

        // New Appointment form
        public NewAppointmentViewModel NewAppointment { get; set; } = new();
        public List<string> Categories { get; set; } = new();
        public List<ServiceOptionViewModel> ServiceOptions { get; set; } = new();
        public List<DoctorOptionViewModel> Doctors { get; set; } = new();
        public List<string> TimeSlots { get; set; } = new();
    }

    public class DoctorOptionViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Room { get; set; } = string.Empty;
    }
}