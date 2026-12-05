namespace KapSolb.ViewModels
{
    // What the calorie form sends (JSON)
    public class CalorieInputViewModel
    {
        public int Age { get; set; }
        public string Sex { get; set; } = "";              // "Male" or "Female"
        public string Unit { get; set; } = "Metric";       // "Metric" or "Imperial"
        public decimal Height { get; set; }                 // cm, or total inches
        public decimal Weight { get; set; }                 // current: kg or lbs
        public decimal TargetWeight { get; set; }           // goal: kg or lbs
        public string ActivityLevel { get; set; } = "";     // e.g. "Sedentary"
        public decimal ChangePerWeek { get; set; }          // kg or lbs per week
    }

    // "Your Daily Calorie Goal" card
    public class CalorieResultViewModel
    {
        public int Bmr { get; set; }                // energy used at rest per day
        public int DailyBurn { get; set; }          // BMR x activity level
        public int DailyFoodGoal { get; set; }      // calories to eat per day
        public decimal ChangePerWeek { get; set; }
        public string ChangeUnit { get; set; } = "kg";
        public int WeeksToGoal { get; set; }
        public string Goal { get; set; } = "";      // "Lose", "Gain" or "Maintain"
        public string? Note { get; set; }           // set when the safety floor was used
        public string Date { get; set; } = "";
    }
}