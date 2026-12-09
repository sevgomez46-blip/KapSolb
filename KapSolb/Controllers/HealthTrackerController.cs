using System.Security.Claims;
using KapSolb.Data;
using KapSolb.Models;
using KapSolb.Services;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = AuthenticationService.UserScheme)]
    public partial class HealthTrackerController : Controller
    {
        private readonly ApplicationDbContext _db;

        public HealthTrackerController(ApplicationDbContext db)
        {
            _db = db;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // GET /HealthTracker/Bmi
        [HttpGet]
        public IActionResult Bmi()
        {
            return View();
        }

        // POST /HealthTracker/Bmi   (JSON in, JSON out)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Bmi([FromBody] BmiInputViewModel input)
        {
            if (input == null)
            {
                return BadRequest(new { error = "Please enter your height and weight." });
            }

            // BE-04: age and gender are required (checked on the server, not only in the browser)
            if (input.Age == null || input.Age < 2 || input.Age > 120)
            {
                return BadRequest(new { error = "Please enter a valid age (2 to 120)." });
            }

            if (input.Sex != "Male" && input.Sex != "Female")
            {
                return BadRequest(new { error = "Please choose a gender." });
            }

            string unit = input.Unit == "Imperial" ? "Imperial" : "Metric";

            string? error = CheckRange(input.Height, input.Weight, unit);
            if (error != null)
            {
                return BadRequest(new { error = error });
            }

            decimal bmi = CalculateBmi(input.Height, input.Weight, unit);

            var record = new BmiRecord();
            record.UserId = CurrentUserId;
            record.Height = input.Height;
            record.Weight = input.Weight;
            record.Unit = unit;
            record.BmiValue = bmi;
            record.Status = BmiStatus(bmi);
            record.RecordedAt = DateTime.Now;

            _db.BmiRecords.Add(record);
            await _db.SaveChangesAsync();

            return Json(ToResult(record));
        }

        // GET /HealthTracker/BmiStats   (JSON for the summary box and chart)
        [HttpGet]
        public async Task<IActionResult> BmiStats()
        {
            int userId = CurrentUserId;
            int year = DateTime.Today.Year;
            int month = DateTime.Today.Month;

            var records = await _db.BmiRecords
                .Where(r => r.UserId == userId)
                .OrderBy(r => r.RecordedAt)
                .ToListAsync();

            var stats = new BmiStatsViewModel();

            string[] labels = { "Jan", "Feb", "Mar", "Apr", "May", "Jun",
                                "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };

            for (int m = 1; m <= 12; m++)
            {
                var inMonth = records
                    .Where(r => r.RecordedAt.Year == year && r.RecordedAt.Month == m)
                    .ToList();

                var bar = new BmiMonthViewModel();
                bar.Label = labels[m - 1];
                if (inMonth.Count > 0)
                {
                    bar.Value = Math.Round(inMonth.Average(r => r.BmiValue), 1);
                }
                stats.Months.Add(bar);
            }

            if (records.Count == 0)
            {
                return Json(stats);
            }

            var latest = records[records.Count - 1];
            stats.Latest = ToResult(latest);

            var thisMonth = records
                .Where(r => r.RecordedAt.Year == year && r.RecordedAt.Month == month)
                .ToList();
            if (thisMonth.Count > 0)
            {
                stats.MonthlyAverage = Math.Round(thisMonth.Average(r => r.BmiValue), 1);
            }

            DateTime since = DateTime.Now.AddDays(-30);
            var first = records.FirstOrDefault(r => r.RecordedAt >= since);
            if (first != null)
            {
                stats.Change30Day = Math.Round(latest.BmiValue - first.BmiValue, 1);
            }

            return Json(stats);
        }

        // ---------- helpers ----------

        // BE-05: one precise formula for both unit systems.
        // Imperial is converted to metric first, so 170 cm / 65 kg and the same
        // height/weight in inches/lbs give the same BMI. Round only once, at the end.
        private const decimal CmPerInch = 2.54m;
        private const decimal KgPerLb = 0.45359237m;

        private static decimal ToCm(decimal height, string unit) =>
            unit == "Imperial" ? height * CmPerInch : height;

        private static decimal ToKg(decimal weight, string unit) =>
            unit == "Imperial" ? weight * KgPerLb : weight;

        private static int WholeNumber(decimal value) =>
            (int)Math.Round(value, 0, MidpointRounding.AwayFromZero);

        private static decimal CalculateBmi(decimal height, decimal weight, string unit)
        {
            decimal meters = ToCm(height, unit) / 100m;
            decimal kg = ToKg(weight, unit);
            return Math.Round(kg / (meters * meters), 1, MidpointRounding.AwayFromZero);
        }

        private static string BmiStatus(decimal bmi)
        {
            if (bmi < 18.5m) return "Underweight";
            if (bmi < 25m) return "Normal";
            if (bmi < 30m) return "Pre-obesity";
            if (bmi < 35m) return "Obesity";
            return "Severe Obesity";
        }

        private static string? CheckRange(decimal height, decimal weight, string unit)
        {
            if (unit == "Imperial")
            {
                if (height < 20 || height > 100) return "Height must be 20 to 100 inches.";
                if (weight < 5 || weight > 660) return "Weight must be 5 to 660 lbs.";
                return null;
            }

            if (height < 50 || height > 250) return "Height must be 50 to 250 cm.";
            if (weight < 2 || weight > 300) return "Weight must be 2 to 300 kg.";
            return null;
        }

        private static BmiResultViewModel ToResult(BmiRecord record)
        {
            var result = new BmiResultViewModel();
            result.Bmi = record.BmiValue;
            result.Status = record.Status;
            result.Date = record.RecordedAt.ToString("MMM d, yyyy");

            // BE-05: whole-number metric values for display (also for imperial input)
            result.HeightCm = WholeNumber(ToCm(record.Height, record.Unit));
            result.WeightKg = WholeNumber(ToKg(record.Weight, record.Unit));
            return result;
        }
    }
}