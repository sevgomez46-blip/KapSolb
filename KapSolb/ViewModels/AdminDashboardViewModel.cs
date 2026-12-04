using KapSolb.Models;

namespace KapSolb.ViewModels
{
    // Admin Dashboard page
    public class AdminDashboardViewModel
    {
        public string AdminName { get; set; } = string.Empty;
        public string TodayText { get; set; } = string.Empty;

        // Stat cards
        public int TodayAppointments { get; set; }
        public int PendingAppointments { get; set; }
        public int PendingRequests { get; set; }
        public int ReadyForPickup { get; set; }
        public int LowStockCount { get; set; }
        public int CriticalStockCount { get; set; }
        public int AvailableDoctors { get; set; }
        public int TotalDoctors { get; set; }
        public int TotalResidents { get; set; }

        // Lists
        public List<Appointment> TodaysAppointments { get; set; } = new();
        public List<Medicine> LowStockMedicines { get; set; } = new();
        public List<Announcement> RecentAnnouncements { get; set; } = new();
    }
}