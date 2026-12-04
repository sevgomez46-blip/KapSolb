namespace KapSolb.ViewModels
{
    public class DashboardViewModel
    {
        public string TodayText { get; set; } = string.Empty;

        public int PendingCount { get; set; }
        public int PendingSinceYesterday { get; set; }
        public int TodayCount { get; set; }
        public int CompletedToday { get; set; }
        public int MedicinesInStock { get; set; }
        public int RunningLow { get; set; }
        public int DoctorsOnDuty { get; set; }
        public int DoctorsScheduled { get; set; }

        public List<AppointmentCardViewModel> TodayAppointments { get; set; } = new();
        public List<LowStockItemViewModel> LowStock { get; set; } = new();
        public List<string> TimeSlots { get; set; } = new();
    }

    public class LowStockItemViewModel
    {
        public string Name { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public bool IsCritical { get; set; }
    }
}