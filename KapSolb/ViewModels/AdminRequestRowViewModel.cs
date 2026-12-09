namespace KapSolb.ViewModels
{
    public class AdminRequestsPageViewModel
    {
        public string? Status { get; set; }
        public string? Type { get; set; }            // request type (service name), null = all
        public List<string> Types { get; set; } = new();

        public int PendingCount { get; set; }
        public int ReadyCount { get; set; }
        public int ClaimedCount { get; set; }
        public int ClosedCount { get; set; }   // rejected + cancelled + not claimed

        public List<AdminRequestRowViewModel> Rows { get; set; } = new();
        public List<MedicineOptionViewModel> Medicines { get; set; } = new();
    }

    public class MedicineOptionViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Quantity { get; set; }
    }

    public class AdminRequestRowViewModel
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;
        public string ServiceName { get; set; } = string.Empty;
        public bool IsMedicine { get; set; }   // only medicine requests use stock
        public string Details { get; set; } = string.Empty;
        public string ClaimMethod { get; set; } = string.Empty;
        public string ClaimDateText { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;      // Pending, ReadyForPickup, Claimed, Cancelled, Rejected, NotClaimed
        public string StatusText { get; set; } = string.Empty;  // shown on screen
        public DateTime CreatedAt { get; set; }
        public List<AdminRequestItemViewModel> Items { get; set; } = new();
    }

    public class AdminRequestItemViewModel
    {
        public int Id { get; set; }   // RequestItemId
        public string MedicineName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public int InStock { get; set; }
        public bool NotEnough => InStock < Quantity;
    }
}