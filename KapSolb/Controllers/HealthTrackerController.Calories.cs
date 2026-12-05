using KapSolb.Models;
using KapSolb.Models.Enums;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Controllers
{
    // Calorie part of HealthTrackerController (same controller, second file)
    public partial class HealthTrackerController
    {
        // GET /HealthTracker/Calories
        [HttpGet]
        public IActionResult Calories()
        {
            return View();
        }

        // POST /HealthTracker/Calories   (JSON in, JSON out)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Calories([FromBody] CalorieInputViewModel input)
        {
            if (input == null)
            {
                return BadRequest(new { error = "Please fill in the form." });
            }

            string unit = input.Unit == "Imperial" ? "Imperial" : "Metric";

            if (input.Sex != "Male" && input.Sex != "Female")
            {
                return BadRequest(new { error = "Please choose a gender." });
            }

            if (input.Age < 15 || input.Age > 100)
            {
                return BadRequest(new { error = "Age must be 15 to 100." });
            }

            string? error = CheckRange(input.Height, input.Weight, unit);
            if (error != null)
            {
                return BadRequest(new { error = error });
            }

            if (CheckRange(input.Height, input.TargetWeight, unit) != null)
            {
                return BadRequest(new { error = "Please enter a realistic goal weight." });
            }

            bool activityOk = Enum.TryParse<ActivityLevel>(input.ActivityLevel, out var activity)
                && Enum.IsDefined(typeof(ActivityLevel), activity);
            if (!activityOk)
            {
                return BadRequest(new { error = "Please choose an activity level." });
            }

            decimal[] allowed = unit == "Imperial"
                ? new[] { 0.5m, 1m, 1.5m, 2m }
                : new[] { 0.25m, 0.5m, 0.75m, 1m };
            if (!allowed.Contains(input.ChangePerWeek))
            {
                return BadRequest(new { error = "Please choose how fast you want to reach your goal." });
            }

            decimal bmr = CalculateBmr(input.Height, input.Weight, input.Age, input.Sex, unit);
            int dailyBurn = (int)Math.Round(bmr * ActivityFactor(activity));

            // Calories per day for the chosen weekly change
            decimal caloriesPerUnit = unit == "Imperial" ? 3500m : 7700m;
            int adjust = (int)Math.Round(input.ChangePerWeek * caloriesPerUnit / 7m);

            string goal = GoalText(input.Weight, input.TargetWeight);
            int weeks = 0;

            if (goal == "Maintain")
            {
                adjust = 0;
            }
            else
            {
                decimal diff = Math.Abs(input.TargetWeight - input.Weight);
                weeks = (int)Math.Ceiling(diff / input.ChangePerWeek);
                if (goal == "Lose") adjust = -adjust;
            }

            int foodGoal = dailyBurn + adjust;

            // Safety floor
            int minimum = input.Sex == "Male" ? 1500 : 1200;
            string? note = null;
            if (foodGoal < minimum)
            {
                foodGoal = minimum;
                note = $"Raised to the safe minimum of {minimum} cal/day. Please consult the health center before eating less.";
            }

            var record = new CalorieRecord();
            record.UserId = CurrentUserId;
            record.Age = input.Age;
            record.Sex = input.Sex;
            record.Height = input.Height;
            record.Weight = input.Weight;
            record.TargetWeight = input.TargetWeight;
            record.Unit = unit;
            record.ActivityLevel = activity;
            record.ChangePerWeek = input.ChangePerWeek;
            record.DailyBurn = dailyBurn;
            record.DailyFoodGoal = foodGoal;
            record.WeeksToGoal = weeks;
            record.RecordedAt = DateTime.Now;

            _db.CalorieRecords.Add(record);
            await _db.SaveChangesAsync();

            return Json(ToCalorieResult(record, note));
        }

        // GET /HealthTracker/CaloriesLatest   (last saved result, or null)
        [HttpGet]
        public async Task<IActionResult> CaloriesLatest()
        {
            int userId = CurrentUserId;

            var latest = await _db.CalorieRecords
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.RecordedAt)
                .FirstOrDefaultAsync();

            if (latest == null)
            {
                return Json(null);
            }

            return Json(ToCalorieResult(latest, null));
        }

        // ---------- calorie helpers ----------

        // Mifflin-St Jeor formula (uses kg and cm)
        private static decimal CalculateBmr(decimal height, decimal weight, int age, string sex, string unit)
        {
            decimal kg = unit == "Imperial" ? weight * 0.453592m : weight;
            decimal cm = unit == "Imperial" ? height * 2.54m : height;

            decimal bmr = 10m * kg + 6.25m * cm - 5m * age;
            return sex == "Male" ? bmr + 5m : bmr - 161m;
        }

        private static decimal ActivityFactor(ActivityLevel level)
        {
            switch (level)
            {
                case ActivityLevel.Sedentary: return 1.2m;
                case ActivityLevel.LightlyActive: return 1.375m;
                case ActivityLevel.ModeratelyActive: return 1.55m;
                case ActivityLevel.VeryActive: return 1.725m;
                default: return 1.9m;   // ExtraActive
            }
        }

        private static string GoalText(decimal weight, decimal target)
        {
            if (Math.Abs(target - weight) < 0.1m) return "Maintain";
            return target < weight ? "Lose" : "Gain";
        }

        private static CalorieResultViewModel ToCalorieResult(CalorieRecord record, string? note)
        {
            var result = new CalorieResultViewModel();
            decimal bmr = CalculateBmr(record.Height, record.Weight, record.Age, record.Sex, record.Unit);
            result.Bmr = (int)Math.Round(bmr);
            result.DailyBurn = record.DailyBurn;
            result.DailyFoodGoal = record.DailyFoodGoal;
            result.ChangePerWeek = record.ChangePerWeek;
            result.ChangeUnit = record.Unit == "Imperial" ? "lbs" : "kg";
            result.WeeksToGoal = record.WeeksToGoal;
            result.Goal = GoalText(record.Weight, record.TargetWeight);
            result.Note = note;
            result.Date = record.RecordedAt.ToString("MMM d, yyyy");
            return result;
        }
    }
}