namespace KapSolb.ViewModels
{
    public class EditScheduleViewModel
    {
        public int Id { get; set; }
        public List<string> Days { get; set; } = new();
        public string Hours { get; set; } = string.Empty;
        public string? Room { get; set; }
    }
}