using KapSolb.Data;
using KapSolb.Models;
using KapSolb.Models.Enums;
using KapSolb.Services.Interfaces;
using KapSolb.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Services
{
    public class StatisticsService : IStatisticsService
    {
        private readonly ApplicationDbContext _context;

        private static readonly List<string> PeriodOptions = new()
        {
            "This Month", "Last 3 Months", "Last 6 Months", "This Year"
        };

        public StatisticsService(ApplicationDbContext context)
        {
            _context = context;
        }

        // ===================== DASHBOARD =====================

        public async Task<AdminDashboardViewModel> GetDashboardAsync(string adminName)
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            var medicines = await _context.Medicines.ToListAsync();

            return new AdminDashboardViewModel
            {
                AdminName = adminName,
                TodayText = today.ToString("dddd, MMMM d, yyyy"),

                TodayAppointments = await _context.Appointments.CountAsync(a =>
                    a.AppointmentDate >= today && a.AppointmentDate < tomorrow
                    && a.Status != AppointmentStatus.Cancelled),
                PendingAppointments = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending),

                PendingRequests = await _context.AssistanceRequests.CountAsync(r => r.Status == RequestStatus.Pending),
                ReadyForPickup = await _context.AssistanceRequests.CountAsync(r => r.Status == RequestStatus.ReadyForPickup),

                LowStockCount = medicines.Count(m => StockLevel(m.Quantity) != "in"),
                CriticalStockCount = medicines.Count(m => StockLevel(m.Quantity) == "critical"),

                AvailableDoctors = await _context.Doctors.CountAsync(d => d.IsAvailable),
                TotalDoctors = await _context.Doctors.CountAsync(),
                TotalResidents = await _context.Users.CountAsync(),

                TodaysAppointments = await _context.Appointments
                    .Include(a => a.Service)
                    .Include(a => a.Doctor)
                    .Where(a => a.AppointmentDate >= today && a.AppointmentDate < tomorrow
                             && a.Status != AppointmentStatus.Cancelled)
                    .OrderBy(a => a.AppointmentDate)
                    .ToListAsync(),

                LowStockMedicines = medicines
                    .Where(m => StockLevel(m.Quantity) != "in")
                    .OrderBy(m => m.Quantity)
                    .Take(5)
                    .ToList(),

                RecentAnnouncements = await _context.Announcements
                    .OrderByDescending(a => a.PostedAt)
                    .Take(3)
                    .ToListAsync()
            };
        }

        // ===================== STATISTICS (her page) =====================

        public async Task<StatisticsViewModel> GetStatisticsAsync(string? period, string? department)
        {
            if (string.IsNullOrWhiteSpace(period) || !PeriodOptions.Contains(period)) period = "This Month";
            var (start, end, prevStart, prevEnd, compareText) = GetRange(period);

            var departments = await _context.Departments
                .OrderBy(d => d.Name)
                .Select(d => d.Name)
                .ToListAsync();
            if (!string.IsNullOrWhiteSpace(department) && !departments.Contains(department)) department = null;

            // Everything from the earliest date we need (bars go back 6 months, or to Jan for This Year)
            var firstOfMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var barsStart = period == "This Year" ? new DateTime(DateTime.Today.Year, 1, 1) : firstOfMonth.AddMonths(-5);
            var loadFrom = new[] { barsStart, prevStart }.Min();

            var appointments = await _context.Appointments
                .Include(a => a.Service).ThenInclude(s => s!.Department)
                .Where(a => a.AppointmentDate >= loadFrom && a.Status != AppointmentStatus.Cancelled)
                .ToListAsync();

            // Department filter (by the service's department)
            if (department != null)
            {
                appointments = appointments.Where(a => DeptName(a) == department).ToList();
            }

            var current = appointments.Where(a => a.AppointmentDate >= start && a.AppointmentDate < end).ToList();
            var previous = appointments.Where(a => a.AppointmentDate >= prevStart && a.AppointmentDate < prevEnd).ToList();

            // ---- Top cards ----
            var medicineUsage = -(await _context.StockMovements
                .Where(s => s.CreatedAt >= start && s.CreatedAt < end && s.ChangeQty < 0 && s.Reason.StartsWith("Pickup"))
                .SumAsync(s => (int?)s.ChangeQty) ?? 0);

            var waits = current
                .Where(a => a.CheckedInAt.HasValue && a.ServedAt.HasValue && a.ServedAt > a.CheckedInAt)
                .Select(a => (a.ServedAt!.Value - a.CheckedInAt!.Value).TotalMinutes)
                .ToList();

            var change = previous.Count == 0
                ? (current.Count > 0 ? 100 : 0)
                : (int)Math.Round((current.Count - previous.Count) * 100.0 / previous.Count);

            var vm = new StatisticsViewModel
            {
                Period = period,
                Department = department,
                Periods = PeriodOptions,
                Departments = departments,

                PatientsServed = current.Count(a => a.Status == AppointmentStatus.Completed),
                Appointments = current.Count,
                MedicineUsage = medicineUsage,
                AverageWait = waits.Any() ? (int)Math.Round(waits.Average()) : 0,
                CompareText = $"{(change >= 0 ? "+" : "")}{change}% {compareText}"
            };

            // ---- Month bars ----
            var monthCount = ((firstOfMonth.Year - barsStart.Year) * 12) + firstOfMonth.Month - barsStart.Month + 1;
            var bars = new List<MonthBarViewModel>();
            for (var i = 0; i < monthCount; i++)
            {
                var mStart = barsStart.AddMonths(i);
                var mEnd = mStart.AddMonths(1);
                bars.Add(new MonthBarViewModel
                {
                    Label = mStart.ToString("MMM"),
                    Value = appointments.Count(a => a.AppointmentDate >= mStart && a.AppointmentDate < mEnd)
                });
            }

            var max = bars.Any() ? bars.Max(b => b.Value) : 0;
            foreach (var b in bars)
            {
                b.Percent = max == 0 ? 0 : (int)Math.Round(b.Value * 100.0 / max);
                b.IsTop = max > 0 && b.Value == max;
            }
            vm.Months = bars;

            // ---- Department summary ----
            vm.Summary = departments
                .Where(d => department == null || d == department)
                .Select(d =>
                {
                    var now = current.Count(a => DeptName(a) == d);
                    var before = previous.Count(a => DeptName(a) == d);
                    return new DepartmentSummaryViewModel
                    {
                        Name = d,
                        FilterName = d,
                        Visits = now,
                        OnTrack = now >= before
                    };
                })
                .OrderByDescending(s => s.Visits)
                .ToList();

            return vm;
        }

        // ===================== HELPERS =====================

        // Period -> date range, the range before it, and the compare text
        private static (DateTime Start, DateTime End, DateTime PrevStart, DateTime PrevEnd, string CompareText) GetRange(string period)
        {
            var today = DateTime.Today;
            var firstOfMonth = new DateTime(today.Year, today.Month, 1);
            var tomorrow = today.AddDays(1);

            return period switch
            {
                "Last 3 Months" => (firstOfMonth.AddMonths(-2), tomorrow,
                                    firstOfMonth.AddMonths(-5), firstOfMonth.AddMonths(-2), "from the 3 months before"),
                "Last 6 Months" => (firstOfMonth.AddMonths(-5), tomorrow,
                                    firstOfMonth.AddMonths(-11), firstOfMonth.AddMonths(-5), "from the 6 months before"),
                "This Year" => (new DateTime(today.Year, 1, 1), tomorrow,
                                    new DateTime(today.Year - 1, 1, 1), new DateTime(today.Year, 1, 1), "from last year"),
                _ => (firstOfMonth, tomorrow,
                                    firstOfMonth.AddMonths(-1), firstOfMonth, "from last month")
            };
        }

        private static string DeptName(Appointment a) => a.Service?.Department?.Name ?? "Other";

        // Same rule as the Medicine Stocks page (percent of 500)
        private static string StockLevel(int quantity)
        {
            var max = Math.Max(500, quantity);
            var percent = max <= 0 ? 0 : Math.Min(100, quantity * 100 / max);
            return percent <= 10 ? "critical" : percent <= 30 ? "low" : "in";
        }
    }
}