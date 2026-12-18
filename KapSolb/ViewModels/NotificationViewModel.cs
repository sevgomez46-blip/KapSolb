namespace KapSolb.ViewModels
{
    public class NotificationItemViewModel
    {
        public int Id { get; set; }
        public string Type { get; set; } = "";      // Appointment, Medicine, Advisory, Trivia
        public string Title { get; set; } = "";
        public string Message { get; set; } = "";
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
        public string TimeAgo { get; set; } = "";   // "5 min ago", "2 days ago"
        public int? ReferenceId { get; set; }
    }

    // GET /Notifications?type=
    public class NotificationsPageViewModel
    {
        public string? SelectedType { get; set; }   // null = All
        public int UnreadCount { get; set; }
        public int TotalCount { get; set; }         // for "All (4)"
        public List<NotificationItemViewModel> Items { get; set; } = new();
    }
}