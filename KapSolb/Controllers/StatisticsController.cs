using System.Text;
using KapSolb.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = "AdminCookie")]
    public class StatisticsController : Controller
    {
        private readonly IStatisticsService _stats;

        public StatisticsController(IStatisticsService stats)
        {
            _stats = stats;
        }

        // The page's dropdown sends "dept"
        [HttpGet]
        public async Task<IActionResult> Index(string? period, string? dept)
        {
            return View(await _stats.GetStatisticsAsync(period, dept));
        }

        // Same data as JSON: /Statistics/Data?period=This Year
        [HttpGet]
        public async Task<IActionResult> Data(string? period, string? dept)
        {
            return Json(await _stats.GetStatisticsAsync(period, dept));
        }

        // Export Report: downloads a CSV file (opens in Excel)
        [HttpGet]
        public async Task<IActionResult> Export(string? period, string? dept)
        {
            var vm = await _stats.GetStatisticsAsync(period, dept);
            var sb = new StringBuilder();

            void Row(params object?[] cells) =>
                sb.AppendLine(string.Join(",", cells.Select(c => Csv(c?.ToString() ?? ""))));

            Row("KapSolb Barangay Health Center - Statistics Report");
            Row("Period", vm.Period);
            Row("Dates", vm.RangeText);
            Row("Department", vm.Department ?? "All Departments");
            Row("Generated", DateTime.Now.ToString("MMM d, yyyy h:mm tt"));
            sb.AppendLine();

            Row("Summary", "Value", "Change");
            Row("Patients served", vm.PatientsServed, vm.ServedChangeText);
            Row("Appointments", vm.Appointments, vm.AppointmentsChangeText);
            Row("Medicine given out (pcs)", vm.MedicineGivenOut, "");
            Row("Requests claimed", vm.ClaimedRequests, "");
            sb.AppendLine();

            Row(vm.ChartTitle);
            Row("Period", "Appointments");
            foreach (var b in vm.Months)
            {
                Row(b.Label, b.Value);
            }
            sb.AppendLine();

            Row("Department summary");
            Row("Department", "Duty days", "Duty days per month", "Visits");
            foreach (var s in vm.Summary)
            {
                Row(s.Name, s.DutyDays, s.DutyDaysPerMonth, s.Visits);
            }

            // UTF-8 with BOM so Excel shows the dash and special characters correctly
            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            var fileName = $"KapSolb-Report-{vm.Period.Replace(" ", "-")}-{DateTime.Now:yyyyMMdd}.csv";
            return File(bytes, "text/csv", fileName);
        }

        // Wraps a value in quotes if it has a comma, quote or new line
        private static string Csv(string value) =>
            value.Contains(',') || value.Contains('"') || value.Contains('\n')
                ? "\"" + value.Replace("\"", "\"\"") + "\""
                : value;
    }
}