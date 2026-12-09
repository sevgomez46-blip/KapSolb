namespace KapSolb.ViewModels
{
    public class MyAppointmentItemViewModel
    {
        public int Id { get; set; }
        public bool IsRequest { get; set; }
        public string Code { get; set; } = "";
        public string Title { get; set; } = "";
        public DateTime Date { get; set; }
        public string? TimeOrPlace { get; set; }
        public string? Summary { get; set; }
        public string Status { get; set; } = "";
        public bool CanCancel { get; set; }
        public bool CanDelete { get; set; }

        // Lucernas #2: Rescheduled -> resident can Accept
        public bool CanAccept { get; set; }
    }
}