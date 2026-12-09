using System.ComponentModel.DataAnnotations;

namespace KapSolb.ViewModels
{
    // What the BMI calculator sends (JSON)
    public class BmiInputViewModel
    {
        [Range(0.1, 1000)]
        public decimal Height { get; set; }   // Metric: cm. Imperial: total inches

        [Range(0.1, 1000)]
        public decimal Weight { get; set; }   // Metric: kg. Imperial: lbs

        [Required]
        public string Unit { get; set; } = "Metric";   // "Metric" or "Imperial"

        public int? Age { get; set; }                   // required (BE-04)
        public string? Sex { get; set; }                // "Male" or "Female" (BE-04)
    }

    // "Your Current BMI" card
    public class BmiResultViewModel
    {
        public decimal Bmi { get; set; }
        public string Status { get; set; } = "";
        public string Date { get; set; } = "";

        // BE-05: whole-number metric values for display
        public int HeightCm { get; set; }
        public int WeightKg { get; set; }
    }

    // One bar in "Monthly Statistics"
    public class BmiMonthViewModel
    {
        public string Label { get; set; } = "";
        public decimal? Value { get; set; }   // null = no record that month
    }

    // Summary box + chart
    public class BmiStatsViewModel
    {
        public BmiResultViewModel? Latest { get; set; }
        public decimal? MonthlyAverage { get; set; }
        public decimal? Change30Day { get; set; }
        public List<BmiMonthViewModel> Months { get; set; } = new();
    }
}