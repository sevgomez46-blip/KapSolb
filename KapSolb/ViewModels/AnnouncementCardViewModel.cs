namespace KapSolb.ViewModels
{
    public class AnnouncementCardViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Type { get; set; } = "Advisory";   // Advisory, Event, Urgent
        public string Message { get; set; } = string.Empty;
        public string? Schedule { get; set; }
        public string? Location { get; set; }
        public bool SendSms { get; set; }
        public DateTime Date { get; set; }

        public string TypeKey => Type.ToLower();
        public string DateText => Date.ToString("MMM d, yyyy");
    }
}