using KapSolb.Models;
using KapSolb.Models.Enums;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Controllers
{
    public partial class HealthTrackerController
    {
        // GET /HealthTracker/Calories
        [HttpGet]
        public IActionResult Calories()
        {
            return View();
        }

        // POST /HealthTracker/Calories
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Calories(
            [FromBody] CalorieInputViewModel input)
        {
            if (input == null || !ModelState.IsValid)
            {
                return BadRequest(new
                {
                    error = "Please fill in the form correctly."
                });
            }

            string unit = input.Unit == "Imperial"
                ? "Imperial"
                : "Metric";

            // Validate gender
            if (input.Sex != "Male" &&
                input.Sex != "Female")
            {
                return BadRequest(new
                {
                    error = "Please choose a gender."
                });
            }

            // Validate age
            if (input.Age < 15 || input.Age > 100)
            {
                return BadRequest(new
                {
                    error = "Age must be 15 to 100."
                });
            }

            // Validate height and current weight
            string? error = CheckRange(
                input.Height,
                input.Weight,
                unit
            );

            if (error != null)
            {
                return BadRequest(new
                {
                    error = error
                });
            }

            // Validate target weight
            if (CheckRange(
                input.Height,
                input.TargetWeight,
                unit) != null)
            {
                return BadRequest(new
                {
                    error = "Please enter a valid goal weight."
                });
            }

            // Validate activity level
            bool activityOk =
                Enum.TryParse<ActivityLevel>(
                    input.ActivityLevel,
                    out var activity
                )
                && Enum.IsDefined(
                    typeof(ActivityLevel),
                    activity
                );

            if (!activityOk)
            {
                return BadRequest(new
                {
                    error = "Please choose an activity level."
                });
            }

            // Detect maintenance, weight loss or gain
            string goal = GoalText(
                input.Weight,
                input.TargetWeight
            );

            bool maintaining = goal == "Maintain";

            decimal[] allowed = unit == "Imperial"
                ? new[] { 0.5m, 1m, 1.5m, 2m }
                : new[] { 0.25m, 0.5m, 0.75m, 1m };

            // Frequency is required only for weight change
            if (!maintaining &&
                !allowed.Contains(input.ChangePerWeek))
            {
                return BadRequest(new
                {
                    error = "Please choose how fast you want to reach your goal."
                });
            }

            decimal changePerWeek = maintaining
                ? 0m
                : input.ChangePerWeek;

            // Perform BMI and calorie assessment
            var result = BuildCalorieAssessment(
                input.Age,
                input.Sex,
                input.Height,
                input.Weight,
                input.TargetWeight,
                unit,
                activity,
                changePerWeek
            );

            // Do not save blocked plans
            if (!result.PlanAllowed)
            {
                return UnprocessableEntity(result);
            }

            // Save calorie result
            var record = new CalorieRecord();

            record.UserId = CurrentUserId;
            record.Age = input.Age;
            record.Sex = input.Sex;
            record.Height = input.Height;
            record.Weight = input.Weight;
            record.TargetWeight = input.TargetWeight;
            record.Unit = unit;
            record.ActivityLevel = activity;

            record.ChangePerWeek =
                result.ChangePerWeek!.Value;

            record.DailyBurn =
                result.DailyBurn!.Value;

            record.DailyFoodGoal =
                result.DailyFoodGoal!.Value;

            record.WeeksToGoal =
                result.WeeksToGoal!.Value;

            record.RecordedAt = DateTime.Now;

            _db.CalorieRecords.Add(record);

            await _db.SaveChangesAsync();

            result.Date = record.RecordedAt.ToString(
                "MMM d, yyyy"
            );

            return Json(result);
        }

        // GET /HealthTracker/CaloriesLatest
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

            // Reassess saved results
            var result = BuildCalorieAssessment(
                latest.Age,
                latest.Sex,
                latest.Height,
                latest.Weight,
                latest.TargetWeight,
                latest.Unit,
                latest.ActivityLevel,
                latest.ChangePerWeek
            );

            result.Date = latest.RecordedAt.ToString(
                "MMM d, yyyy"
            );

            if (!result.PlanAllowed)
            {
                return UnprocessableEntity(result);
            }

            return Json(result);
        }

        // ==========================================
        // BMI AND CALORIE ASSESSMENT
        // ==========================================

        private static CalorieResultViewModel BuildCalorieAssessment(
            int age,
            string sex,
            decimal height,
            decimal weight,
            decimal targetWeight,
            string unit,
            ActivityLevel activity,
            decimal changePerWeek)
        {
            string goal = GoalText(weight, targetWeight);

            bool maintaining = goal == "Maintain";

            var result = new CalorieResultViewModel
            {
                Goal = goal,

                CurrentWeight = weight,

                TargetWeight = targetWeight,

                WeightUnit = unit == "Imperial"
                    ? "lbs"
                    : "kg",

                ChangeUnit = unit == "Imperial"
                    ? "lbs"
                    : "kg",

                PlanAllowed = false,

                // BE-05: whole-number metric values for display (also for imperial input)
                HeightCm = WholeNumber(ToCm(height, unit)),
                CurrentWeightKg = WholeNumber(ToKg(weight, unit)),
                TargetWeightKg = WholeNumber(ToKg(targetWeight, unit))
            };

            // Validate measurements
            if (CheckRange(height, weight, unit) != null ||
                CheckRange(height, targetWeight, unit) != null)
            {
                return BlockCaloriePlan(
                    result,
                    "The height or weight information is invalid."
                );
            }

            // Adult assessment only
            if (age < 20)
            {
                return BlockCaloriePlan(
                    result,
                    "This calculator uses adult BMI and calorie assessment. " +
                    "Users below 20 years old should consult the barangay " +
                    "health center for age-appropriate nutrition guidance."
                );
            }

            if (age > 100 ||
                (sex != "Male" && sex != "Female"))
            {
                return BlockCaloriePlan(
                    result,
                    "The age or gender information is invalid."
                );
            }

            if (!Enum.IsDefined(
                typeof(ActivityLevel),
                activity))
            {
                return BlockCaloriePlan(
                    result,
                    "The activity level is invalid."
                );
            }

            // ==========================================
            // CALCULATE CURRENT AND TARGET BMI
            // ==========================================

            decimal currentBmi = CalculateBmi(
                height,
                weight,
                unit
            );

            decimal targetBmi = CalculateBmi(
                height,
                targetWeight,
                unit
            );

            result.CurrentBmi = currentBmi;

            result.CurrentBmiStatus =
                BmiStatus(currentBmi);

            result.TargetBmi = targetBmi;

            result.TargetBmiStatus =
                BmiStatus(targetBmi);

            // ==========================================
            // UPDATED BMI WARNING RULES
            // Based on TARGET BMI
            // ==========================================

            string? note = null;

            // RED WARNING: UNDERWEIGHT TARGET
            if (targetBmi < 18.5m)
            {
                return BlockCaloriePlan(
                    result,
                    "Your target BMI falls within the underweight " +
                    "category. This weight goal requires professional " +
                    "assessment. Please consult your barangay " +
                    "health center."
                );
            }

            // RED WARNING: SEVERE OBESITY TARGET
            // Based on existing KapSolb classification
            if (targetBmi >= 35m)
            {
                return BlockCaloriePlan(
                    result,
                    "Your target BMI falls within KapSolb's highest " +
                    "BMI risk category. Please consult your barangay " +
                    "health center for an appropriate weight goal."
                );
            }

            // YELLOW WARNING: OBESITY TARGET
            // Allow calculation if other safeguards pass
            if (targetBmi >= 30m)
            {
                note =
                    "Your target BMI falls within the obesity " +
                    "category. The calculated result is an estimate, " +
                    "not a medical recommendation. Please consult " +
                    "your barangay health center before pursuing " +
                    "this weight goal.";
            }

            // YELLOW WARNING: PRE-OBESITY TARGET
            // Allow calculation if other safeguards pass
            else if (targetBmi >= 25m)
            {
                note =
                    "Your target BMI falls within the pre-obesity " +
                    "category. Consider seeking guidance from " +
                    "your barangay health center about an " +
                    "appropriate weight goal.";
            }

            // NORMAL TARGET BMI
            // No BMI-based warning.
            // Current BMI alone does not block calculation.

            // ==========================================
            // VALIDATE WEEKLY WEIGHT CHANGE
            // ==========================================

            decimal[] allowed = unit == "Imperial"
                ? new[] { 0.5m, 1m, 1.5m, 2m }
                : new[] { 0.25m, 0.5m, 0.75m, 1m };

            if (!maintaining &&
                !allowed.Contains(changePerWeek))
            {
                return BlockCaloriePlan(
                    result,
                    "The selected weekly weight change is invalid. " +
                    "Please calculate a new assessment."
                );
            }

            if (maintaining)
            {
                changePerWeek = 0m;
            }

            // ==========================================
            // CALCULATE DAILY ENERGY EXPENDITURE
            // ==========================================

            decimal bmr = CalculateBmr(
                height,
                weight,
                age,
                sex,
                unit
            );

            int dailyBurn = WholeNumber(
                bmr * ActivityFactor(activity)
            );

            if (bmr <= 0 || dailyBurn <= 0)
            {
                return BlockCaloriePlan(
                    result,
                    "The calculator could not produce an appropriate " +
                    "energy estimate. Please consult your health center."
                );
            }

            // BE-05: same energy value for both units
            // (7700 kcal per kg; lbs are converted to kg first)
            const decimal caloriesPerKg = 7700m;

            int adjust = 0;
            int weeks = 0;

            if (!maintaining)
            {
                adjust = WholeNumber(
                    ToKg(changePerWeek, unit) * caloriesPerKg / 7m
                );

                decimal difference =
                    Math.Abs(targetWeight - weight);

                weeks = (int)Math.Ceiling(
                    difference / changePerWeek
                );

                if (goal == "Lose")
                {
                    adjust = -adjust;
                }
            }

            int foodGoal = dailyBurn + adjust;

            // ==========================================
            // MINIMUM CALORIE SAFEGUARD
            // ==========================================

            // Existing calculator limits.
            // These are not guaranteed safe intake levels.
            int minimum = sex == "Male"
                ? 1500
                : 1200;

            // RED WARNING: LOW CALORIE GOAL
            // Overrides BMI advisory when necessary
            if (foodGoal < minimum)
            {
                return BlockCaloriePlan(
                    result,
                    "The requested calorie goal falls below this " +
                    "calculator's minimum limit. Please consult your " +
                    "barangay health center for an appropriate " +
                    "calorie and weight goal."
                );
            }

            // ==========================================
            // RETURN CALORIE RESULT
            // ==========================================

            result.Bmr = WholeNumber(bmr);

            result.DailyBurn = dailyBurn;

            result.DailyFoodGoal = foodGoal;

            result.ChangePerWeek = changePerWeek;

            result.WeeksToGoal = weeks;

            // Null for normal target BMI.
            // Advisory message for pre-obesity or obesity.
            result.Note = note;

            result.Error = null;

            result.PlanAllowed = true;

            return result;
        }

        // ==========================================
        // BLOCK CALORIE PLAN
        // ==========================================

        private static CalorieResultViewModel BlockCaloriePlan(
            CalorieResultViewModel result,
            string message)
        {
            result.PlanAllowed = false;

            result.Note = message;

            result.Error = message;

            result.Bmr = null;

            result.DailyBurn = null;

            result.DailyFoodGoal = null;

            result.ChangePerWeek = null;

            result.WeeksToGoal = null;

            return result;
        }

        // ==========================================
        // CALORIE HELPERS
        // ==========================================

        private static decimal CalculateBmr(
            decimal height,
            decimal weight,
            int age,
            string sex,
            string unit)
        {
            // BE-05: same conversion as the BMI calculator
            decimal kg = ToKg(weight, unit);
            decimal cm = ToCm(height, unit);

            decimal bmr =
                10m * kg +
                6.25m * cm -
                5m * age;

            return sex == "Male"
                ? bmr + 5m
                : bmr - 161m;
        }

        private static decimal ActivityFactor(
            ActivityLevel level)
        {
            switch (level)
            {
                case ActivityLevel.Sedentary:
                    return 1.2m;

                case ActivityLevel.LightlyActive:
                    return 1.375m;

                case ActivityLevel.ModeratelyActive:
                    return 1.55m;

                case ActivityLevel.VeryActive:
                    return 1.725m;

                default:
                    return 1.9m;
            }
        }

        private static string GoalText(
            decimal weight,
            decimal target)
        {
            if (Math.Abs(target - weight) < 0.1m)
            {
                return "Maintain";
            }

            return target < weight
                ? "Lose"
                : "Gain";
        }
    }
}