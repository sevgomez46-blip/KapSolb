namespace KapSolb.ViewModels
{
    public class StockRowViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public int MaxQuantity { get; set; } = 500;
        public DateTime ExpiryDate { get; set; }

        public int Percent => MaxQuantity <= 0 ? 0 : Math.Min(100, Quantity * 100 / MaxQuantity);

        public string StatusKey => Percent <= 10 ? "critical" : Percent <= 30 ? "low" : "in";

        public string Status => StatusKey switch
        {
            "critical" => "Critical",
            "low" => "Low Stock",
            _ => "In Stock"
        };

        public bool IsExpiringSoon => ExpiryDate <= DateTime.Today.AddDays(60);
    }
}