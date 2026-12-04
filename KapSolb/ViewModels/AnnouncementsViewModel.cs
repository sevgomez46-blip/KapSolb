namespace KapSolb.ViewModels
{
    public class AnnouncementsViewModel
    {
        public List<AnnouncementCardViewModel> Items { get; set; } = new();
        public List<string> Types { get; set; } = new();
        public string? Search { get; set; }
        public string? Type { get; set; }
        public int ActiveCount { get; set; }
        public AnnouncementFormViewModel Form { get; set; } = new();
    }
}