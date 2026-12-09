namespace KapSolb.ViewModels
{
    public class AppointmentCardViewModel
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;
        public string HealthId { get; set; } = string.Empty;
        public string ContactNo { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string ServiceName { get; set; } = string.Empty;
        public string DoctorName { get; set; } = string.Empty;
        public string Room { get; set; } = string.Empty;
        public DateTime Start { get; set; }
        public DateTime? End { get; set; }
        public string TimeSlot { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
        public string StatusReason { get; set; } = string.Empty;
        public DateTime BookedOn { get; set; }
        public string Status { get; set; } = "Pending";

        public bool IsToday => Start.Date == DateTime.Today;

        public string ScheduleText => End.HasValue
            ? $"{Start:MMM d} • {Start:h:mm tt} - {End.Value:h:mm tt}"
            : $"{Start:MMM d} • {Start:h:mm tt}";
    }
}