namespace KapSolb.ViewModels
{
    public class DoctorCardViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Specialty { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;

        public string Room { get; set; } = string.Empty;        // shown on the card ("No room yet" if empty)
        public string RoomValue { get; set; } = string.Empty;   // the real saved room (for Edit)

        public List<string> Days { get; set; } = new();
        public string Hours { get; set; } = string.Empty;
        public bool IsAvailable { get; set; }
        public bool IsOnDutyToday { get; set; }
        public string? Note { get; set; }   // e.g. "On leave until Nov 30"

        public string Initial
        {
            get
            {
                var parts = Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var last = parts.Length > 0 ? parts[^1] : "?";
                return last.Substring(0, 1).ToUpper();
            }
        }

        public string StatusText => IsAvailable ? Hours : (Note ?? "Not available");
    }
}