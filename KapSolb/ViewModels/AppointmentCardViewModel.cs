namespace KapSolb.ViewModels
{
    public class AppointmentCardViewModel
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;
        public string ServiceName { get; set; } = string.Empty;
        public string DoctorName { get; set; } = string.Empty;
        public DateTime Start { get; set; }
        public DateTime? End { get; set; }
        public string Status { get; set; } = "Pending";
        public string? Notes { get; set; }

        public bool IsToday => Start.Date == DateTime.Today;

        public string ScheduleText => End.HasValue
            ? $"{Start:MMM d} • {Start:h:mm tt} - {End.Value:h:mm tt}"
            : $"{Start:MMM d} • {Start:h:mm tt}";
    }
}