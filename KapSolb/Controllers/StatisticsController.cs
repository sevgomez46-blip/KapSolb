using System.Text;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KapSolb.Controllers
{
    public class StatisticsController : Controller
    {
        // TEMPORARY sample data (same as the Figma). The backend will replace this with real counts.
        private static readonly List<string> _periods = new() { "This Week", "This Month", "Last 3 Months", "This Year" };
        private static readonly List<string> _departments = new() { "General Medicine", "OB-GYN", "Pediatrics" };

        private static readonly Dictionary<string, (double Factor, string Compare)> _periodInfo = new()
        {
            ["This Week"] = (0.25, "from last week"),
            ["This Month"] = (1, "from last month"),
            ["Last 3 Months"] = (3, "from the 3 months before"),
            ["This Year"] = (11, "from last year"),
        };

        // row name, dropdown name, visits per month
        private static readonly List<(string Name, string Filter, int Visits)> _summary = new()
        {
            ("General Medicine", "General Medicine", 142),
            ("Pediatrics",       "Pediatrics",        98),
            ("Maternal Care",    "OB-GYN",            76),
        };

        private static readonly (string Month, int Value)[] _monthly =
        {
            ("Jan", 210), ("Feb", 190), ("Mar", 235), ("Apr", 250), ("May", 245), ("Jun", 270),
            ("Jul", 300), ("Aug", 305), ("Sep", 330), ("Oct", 352), ("Nov", 386)
        };

        // ---------- PAGE ----------
        [HttpGet]
        public IActionResult Index(string? period, string? dept)
        {
            return View(Build(period, dept));
        }

        // ---------- EXPORT (downloads a small PDF) ----------
        [HttpGet]
        public IActionResult Export(string? period, string? dept)
        {
            var m = Build(period, dept);

            var lines = new List<string>
            {
                "KapSolb - Statistics & Reports",
                $"Period: {m.Period}    Department: {m.Department ?? "All Departments"}",
                $"Generated: {DateTime.Now:MMM d, yyyy h:mm tt}",
                "",
                $"Patients served: {m.PatientsServed:N0}",
                $"Appointments: {m.Appointments:N0}",
                $"Medicine usage: {m.MedicineUsage}%",
                $"Average wait: {m.AverageWait} min",
                "",
                "Department summary:"
            };
            foreach (var s in m.Summary)
                lines.Add($"  {s.Name}: {s.Visits} visits ({(s.OnTrack ? "on track" : "behind")})");

            lines.Add("");
            lines.Add("Monthly activity (appointments):");
            foreach (var b in m.Months)
                lines.Add($"  {b.Label}: {b.Value}");

            var fileName = $"KapSolb-Report-{DateTime.Now:yyyyMMdd-HHmm}.pdf";
            return File(BuildPdf(lines), "application/pdf", fileName);
        }

        // ---------- helpers ----------
        private static StatisticsViewModel Build(string? period, string? dept)
        {
            if (period == null || !_periodInfo.ContainsKey(period)) period = "This Month";
            if (dept != null && !_departments.Contains(dept)) dept = null;

            var (factor, compare) = _periodInfo[period];

            var rows = _summary
                .Where(s => dept == null || s.Filter == dept)
                .Select(s => new DepartmentSummaryViewModel
                {
                    Name = s.Name,
                    FilterName = s.Filter,
                    Visits = (int)Math.Round(s.Visits * factor),
                    OnTrack = true
                })
                .ToList();

            // a department's share of all visits, used to scale the totals when one is selected
            double share = dept == null ? 1.0
                : (double)_summary.First(s => s.Filter == dept).Visits / _summary.Sum(s => s.Visits);

            int max = _monthly.Max(x => x.Value);

            return new StatisticsViewModel
            {
                Period = period,
                Department = dept,
                Periods = _periods,
                Departments = _departments,
                PatientsServed = (int)Math.Round(1248 * factor * share),
                Appointments = (int)Math.Round(386 * factor * share),
                MedicineUsage = 92,
                AverageWait = 18,
                CompareText = compare,
                Months = _monthly.Select(x => new MonthBarViewModel
                {
                    Label = x.Month,
                    Value = (int)Math.Round(x.Value * share),
                    Percent = x.Value * 100 / max,
                    IsTop = x.Value == max
                }).ToList(),
                Summary = rows
            };
        }

        // Builds a simple one-page PDF (no extra packages needed)
        private static byte[] BuildPdf(List<string> lines)
        {
            static string Clean(string s)
            {
                var sb = new StringBuilder();
                foreach (var c in s)
                {
                    if (c > 126) sb.Append('?');
                    else if (c == '\\' || c == '(' || c == ')') sb.Append('\\').Append(c);
                    else sb.Append(c);
                }
                return sb.ToString();
            }

            var content = new StringBuilder("BT /F1 12 Tf 50 800 Td 16 TL\n");
            foreach (var line in lines)
                content.Append('(').Append(Clean(line)).Append(") '\n");
            content.Append("ET");
            var stream = content.ToString();

            var pdf = new StringBuilder("%PDF-1.4\n");
            var offsets = new List<int>();
            void Obj(string body)
            {
                offsets.Add(Encoding.ASCII.GetByteCount(pdf.ToString()));
                pdf.Append(body);
            }

            Obj("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
            Obj("2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n");
            Obj("3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>\nendobj\n");
            Obj($"4 0 obj\n<< /Length {Encoding.ASCII.GetByteCount(stream)} >>\nstream\n{stream}\nendstream\nendobj\n");
            Obj("5 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj\n");

            int xref = Encoding.ASCII.GetByteCount(pdf.ToString());
            pdf.Append("xref\n0 6\n0000000000 65535 f \n");
            foreach (var off in offsets)
                pdf.Append(off.ToString("D10")).Append(" 00000 n \n");
            pdf.Append($"trailer\n<< /Size 6 /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF");

            return Encoding.ASCII.GetBytes(pdf.ToString());
        }
    }
}