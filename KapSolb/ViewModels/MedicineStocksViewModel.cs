namespace KapSolb.ViewModels
{
    public class MedicineStocksViewModel
    {
        public List<StockRowViewModel> Rows { get; set; } = new();
        public List<StockRowViewModel> AllMedicines { get; set; } = new();

        public int CriticalCount { get; set; }
        public int LowCount { get; set; }
        public int InStockCount { get; set; }
        public int ExpiringCount { get; set; }

        public string? Search { get; set; }
        public string? Category { get; set; }

        // Card filter: "critical", "low", "in", "expiring", or null (all)
        public string? StatusFilter { get; set; }

        public List<string> Categories { get; set; } = new();

        public StockUpdateViewModel UpdateStock { get; set; } = new();
        public NewMedicineViewModel NewMedicine { get; set; } = new();

        public DateTime LastSync { get; set; }
        public string LastSyncText => LastSync.Date == DateTime.Today
            ? $"Today, {LastSync:h:mm tt}"
            : LastSync.ToString("MMM d, h:mm tt");
    }
}