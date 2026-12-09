using System.Globalization;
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

        // ===================== DASHBOARD (older version, kept for compatibility) =====================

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

        // ===================== STATISTICS & REPORTS =====================

        public async Task<StatisticsViewModel> GetStatisticsAsync(string? period, string? department)
        {
            if (string.IsNullOrWhiteSpace(period) || !PeriodOptions.Contains(period)) period = "This Month";
            var (start, end, prevStart, prevEnd, compareText, monthsInPeriod) = GetRange(period);

            var departments = await _context.Departments
                .OrderBy(d => d.Name)
                .Select(d => d.Name)
                .ToListAsync();
            if (!string.IsNullOrWhiteSpace(department) && !departments.Contains(department)) department = null;

            // Appointments from the start of the previous range to the end of this one
            var appointments = await _context.Appointments
                .Include(a => a.Service).ThenInclude(s => s!.Department)
                .Include(a => a.Doctor).ThenInclude(d => d!.Department)
                .Where(a => a.AppointmentDate >= prevStart && a.AppointmentDate < end
                         && a.Status != AppointmentStatus.Cancelled)
                .ToListAsync();

            if (department != null)
            {
                appointments = appointments.Where(a => DeptName(a) == department).ToList();
            }

            var current = appointments.Where(a => a.AppointmentDate >= start && a.AppointmentDate < end).ToList();
            var previous = appointments.Where(a => a.AppointmentDate >= prevStart && a.AppointmentDate < prevEnd).ToList();

            // Claimed requests (not tied to a department, so only counted for "All Departments")
            var claimed = 0;
            var prevClaimed = 0;
            if (department == null)
            {
                claimed = await _context.AssistanceRequests.CountAsync(r =>
                    r.Status == RequestStatus.Claimed && r.ClaimDate >= start && r.ClaimDate < end);
                prevClaimed = await _context.AssistanceRequests.CountAsync(r =>
                    r.Status == RequestStatus.Claimed && r.ClaimDate >= prevStart && r.ClaimDate < prevEnd);
            }

            var served = current.Count(IsServed) + claimed;
            var prevServed = previous.Count(IsServed) + prevClaimed;

            // Medicine taken out of stock (pickups and corrections)
            var medicineOut = -(await _context.StockMovements
                .Where(s => s.CreatedAt >= start && s.CreatedAt < end && s.ChangeQty < 0)
                .SumAsync(s => (int?)s.ChangeQty) ?? 0);

            var vm = new StatisticsViewModel
            {
                Period = period,
                Department = department,
                Periods = PeriodOptions,
                Departments = departments,
                RangeText = $"{start:MMM d, yyyy} – {end.AddDays(-1):MMM d, yyyy}",
                CompareText = compareText,

                PatientsServed = served,
                ServedChangeText = ChangeText(served, prevServed, compareText),
                Appointments = current.Count,
                AppointmentsChangeText = ChangeText(current.Count, previous.Count, compareText),
                MedicineGivenOut = medicineOut,
                ClaimedRequests = claimed
            };

            // ---- Chart: weeks for This Month, months for the others ----
            var bars = new List<MonthBarViewModel>();
            if (period == "This Month")
            {
                vm.ChartTitle = $"Weekly activity – {start:MMMM yyyy}";
                var weekStart = start;
                var week = 1;
                while (weekStart < end)
                {
                    var weekEnd = weekStart.AddDays(7) < end ? weekStart.AddDays(7) : end;
                    var from = weekStart;
                    bars.Add(new MonthBarViewModel
                    {
                        Label = $"Week {week}",
                        Value = current.Count(a => a.AppointmentDate >= from && a.AppointmentDate < weekEnd)
                    });
                    weekStart = weekEnd;
                    week++;
                }
            }
            else
            {
                vm.ChartTitle = "Monthly activity";
                for (var m = start; m < end; m = m.AddMonths(1))
                {
                    var from = m;
                    var to = m.AddMonths(1);
                    bars.Add(new MonthBarViewModel
                    {
                        Label = m.ToString("MMM"),
                        Value = current.Count(a => a.AppointmentDate >= from && a.AppointmentDate < to)
                    });
                }
            }

            var max = bars.Any() ? bars.Max(b => b.Value) : 0;
            foreach (var b in bars)
            {
                b.Percent = max == 0 ? 0 : (int)Math.Round(b.Value * 100.0 / max);
                b.IsTop = max > 0 && b.Value == max;
            }
            vm.Months = bars;

            var top = bars.FirstOrDefault(b => b.IsTop);
            vm.ChartCaption = top == null
                ? "No appointments in this period yet."
                : $"{top.Label} had the most appointments ({top.Value}).";

            // ---- Department summary: duty days in the period + visits ----
            var staff = await _context.Doctors
                .Include(d => d.Department)
                .Where(d => d.IsAvailable && d.DepartmentId != null)
                .ToListAsync();

            vm.Summary = departments
                .Where(d => department == null || d == department)
                .Select(d =>
                {
                    var schedules = staff
                        .Where(x => x.Department?.Name == d)
                        .Select(x => DoctorSchedule.ParseDays(x.DutyDays))
                        .ToList();

                    var dutyDays = 0;
                    for (var day = start; day < end; day = day.AddDays(1))
                    {
                        var code = day.ToString("ddd", CultureInfo.InvariantCulture);
                        if (schedules.Any(days => days.Contains(code))) dutyDays++;
                    }

                    return new DepartmentSummaryViewModel
                    {
                        Name = d,
                        FilterName = d,
                        Visits = current.Count(a => DeptName(a) == d),
                        DutyDays = dutyDays,
                        DutyDaysPerMonth = (int)Math.Round(dutyDays / (double)monthsInPeriod),
                        MonthsInPeriod = monthsInPeriod
                    };
                })
                .OrderByDescending(s => s.DutyDays)
                .ThenByDescending(s => s.Visits)
                .ToList();

            return vm;
        }

        // ===================== HELPERS =====================

        // Period -> its date range, the range before it, compare text, and number of months
        // This Month = the whole month; Last 3/6 Months = through the end of this month; This Year = Jan to Dec
        private static (DateTime Start, DateTime End, DateTime PrevStart, DateTime PrevEnd, string CompareText, int Months)
            GetRange(string period)
        {
            var today = DateTime.Today;
            var firstOfMonth = new DateTime(today.Year, today.Month, 1);
            var nextMonth = firstOfMonth.AddMonths(1);

            return period switch
            {
                "Last 3 Months" => (firstOfMonth.AddMonths(-2), nextMonth,
                                    firstOfMonth.AddMonths(-5), firstOfMonth.AddMonths(-2), "from the 3 months before", 3),
                "Last 6 Months" => (firstOfMonth.AddMonths(-5), nextMonth,
                                    firstOfMonth.AddMonths(-11), firstOfMonth.AddMonths(-5), "from the 6 months before", 6),
                "This Year" => (new DateTime(today.Year, 1, 1), new DateTime(today.Year + 1, 1, 1),
                                new DateTime(today.Year - 1, 1, 1), new DateTime(today.Year, 1, 1), "from last year", 12),
                _ => (firstOfMonth, nextMonth,
                      firstOfMonth.AddMonths(-1), firstOfMonth, "from last month", 1)
            };
        }

        // Served = approved or done
        private static bool IsServed(Appointment a) =>
            a.Status == AppointmentStatus.Confirmed || a.Status == AppointmentStatus.Completed;

        // Department: the doctor's department first, then the service's
        private static string DeptName(Appointment a) =>
            a.Doctor?.Department?.Name ?? a.Service?.Department?.Name ?? "Other";

        private static string ChangeText(int current, int previous, string compareText)
        {
            if (previous == 0)
                return current == 0 ? $"No change {compareText}" : $"New activity {compareText}";

            var pct = (int)Math.Round((current - previous) * 100.0 / previous);
            return $"{(pct >= 0 ? "+" : "")}{pct}% {compareText}";
        }

        // Same rule as the Medicine Stocks page (percent of 500)
        private static string StockLevel(int quantity)
        {
            var max = Math.Max(500, quantity);
            var percent = max <= 0 ? 0 : Math.Min(100, quantity * 100 / max);
            return percent <= 10 ? "critical" : percent <= 30 ? "low" : "in";
        }
    }
}