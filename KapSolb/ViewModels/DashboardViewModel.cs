namespace KapSolb.ViewModels
{
    public class DashboardViewModel
    {
        public string AdminName { get; set; } = "";
        public string TodayText { get; set; } = "";

        // Pending Requests / Appointments
        public int PendingAppointments { get; set; }
        public int PendingRequests { get; set; }
        public int PendingTotal => PendingAppointments + PendingRequests;

        // Active Advisories (same count as the Announcements page)
        public int ActiveAdvisories { get; set; }

        // Stocks Running Low
        public int RunningLow { get; set; }
        public int CriticalLow { get; set; }
        public List<LowStockItemViewModel> LowStock { get; set; } = new();

        // Doctors on Duty
        public int DoctorsOnDuty { get; set; }
        public int StaffTotal { get; set; }
        public List<OnDutyItemViewModel> OnDuty { get; set; } = new();

        // Today's Appointments
        public int TodayCount { get; set; }
        public int CompletedToday { get; set; }
        public List<DashboardAppointmentItem> TodayAppointments { get; set; } = new();

        // Clinic Activity
        public int Year { get; set; }
        public int ServedThisYear { get; set; }
        public int AppointmentsThisYear { get; set; }
        public int ResidentsTotal { get; set; }

        // Reschedule pop-up (same two slots as the resident booking)
        public List<string> TimeSlots { get; set; } = new();
    }

    public class DashboardAppointmentItem
    {
        public int Id { get; set; }
        public string Code { get; set; } = "";
        public string PatientName { get; set; } = "";
        public string ServiceName { get; set; } = "";
        public string Room { get; set; } = "";
        public DateTime Start { get; set; }
        public string TimeSlot { get; set; } = "";
        public string Status { get; set; } = "";
    }

    public class LowStockItemViewModel
    {
        public string Name { get; set; } = "";
        public int Quantity { get; set; }
        public string Unit { get; set; } = "pcs";
        public bool IsCritical { get; set; }
    }

    public class OnDutyItemViewModel
    {
        public string Name { get; set; } = "";
        public string Position { get; set; } = "";
        public string Room { get; set; } = "";
        public string HoursText { get; set; } = "";
    }
}