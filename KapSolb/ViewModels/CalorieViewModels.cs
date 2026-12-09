namespace KapSolb.ViewModels
{
    // Calorie calculator input
    public class CalorieInputViewModel
    {
        public int Age { get; set; }
        public string Sex { get; set; } = "";
        public string Unit { get; set; } = "Metric";
        public decimal Height { get; set; }
        public decimal Weight { get; set; }
        public decimal TargetWeight { get; set; }
        public string ActivityLevel { get; set; } = "";
        public decimal ChangePerWeek { get; set; }
    }

    // Calorie calculator result
    public class CalorieResultViewModel
    {
        public int? Bmr { get; set; }
        public int? DailyBurn { get; set; }
        public int? DailyFoodGoal { get; set; }
        public decimal? ChangePerWeek { get; set; }
        public string ChangeUnit { get; set; } = "kg";
        public int? WeeksToGoal { get; set; }
        public string Goal { get; set; } = "";

        // Current BMI assessment
        public decimal? CurrentBmi { get; set; }
        public string? CurrentBmiStatus { get; set; }

        // Target BMI assessment
        public decimal? TargetBmi { get; set; }
        public string? TargetBmiStatus { get; set; }

        // Weight information
        public decimal CurrentWeight { get; set; }
        public decimal TargetWeight { get; set; }
        public string WeightUnit { get; set; } = "kg";

        // BE-05: whole-number metric values for display
        public int HeightCm { get; set; }
        public int CurrentWeightKg { get; set; }
        public int TargetWeightKg { get; set; }

        // Health and safety assessment
        public bool PlanAllowed { get; set; }
        public string? Note { get; set; }
        public string? Error { get; set; }

        public string Date { get; set; } = "";
    }
}