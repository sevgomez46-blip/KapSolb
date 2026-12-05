namespace KapSolb.ViewModels
{
    public class UserDashboardViewModel
    {
        public string FirstName { get; set; } = "";
        public string FullName { get; set; } = "";
        public string BarangayHealthId { get; set; } = "";
        public int UnreadNotifications { get; set; }

        public DashboardAnnouncementViewModel? LatestAnnouncement { get; set; }
        public DashboardAppointmentViewModel? NextAppointment { get; set; }
        public DashboardBmiViewModel? LastBmi { get; set; }
        public DashboardCalorieViewModel? LatestCalories { get; set; }

        public int TriviaStreak { get; set; }
        public int TriviaHighestScore { get; set; }

        public List<DashboardDoctorViewModel> DoctorsOnDuty { get; set; } = new();
    }

    public class DashboardAnnouncementViewModel
    {
        public string Title { get; set; } = "";
        public string Type { get; set; } = "";
        public string Message { get; set; } = "";
        public string? Schedule { get; set; }
        public string? Location { get; set; }
        public DateTime PostedAt { get; set; }
    }

    public class DashboardAppointmentViewModel
    {
        public int Id { get; set; }
        public string Code { get; set; } = "";
        public string Service { get; set; } = "";
        public DateTime Date { get; set; }
        public string TimeSlot { get; set; } = "";
        public string Status { get; set; } = "";
    }

    public class DashboardBmiViewModel
    {
        public decimal Bmi { get; set; }
        public string Status { get; set; } = "";
        public string Date { get; set; } = "";
    }

    public class DashboardCalorieViewModel
    {
        public int DailyFoodGoal { get; set; }
        public int DailyBurn { get; set; }
        public int WeeksToGoal { get; set; }
        public string Date { get; set; } = "";
    }

    public class DashboardDoctorViewModel
    {
        public string Name { get; set; } = "";
        public string Position { get; set; } = "";
        public string Department { get; set; } = "";
        public string? Room { get; set; }
        public string Hours { get; set; } = "";
    }
}