using System.Globalization;
using System.Security.Claims;
using KapSolb.Data;
using KapSolb.Models.Enums;
using KapSolb.Services.Interfaces;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = KapSolb.Services.AuthenticationService.AdminCookie)]
    public class AdminController : Controller
    {
        // Same booking hours as the Appointments page (4:00 PM is the last slot)
        private static readonly TimeSpan OpeningTime = new TimeSpan(8, 0, 0);
        private static readonly TimeSpan LastSlot = new TimeSpan(16, 0, 0);

        private readonly ApplicationDbContext _context;
        private readonly IAdminAppointmentService _appointments;
        private readonly IAnnouncementService _announcements;

        public AdminController(
            ApplicationDbContext context,
            IAdminAppointmentService appointments,
            IAnnouncementService announcements)
        {
            _context = context;
            _appointments = appointments;
            _announcements = announcements;
        }

        private int CurrentAdminId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // ---------- DASHBOARD ----------
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);
            var yearStart = new DateTime(today.Year, 1, 1);
            var nextYear = yearStart.AddYears(1);

            // Today's appointments: same rule as the Appointments page (everything except Cancelled)
            var todays = await _context.Appointments
                .Include(a => a.Service)
                .Include(a => a.Doctor)
                .Where(a => a.AppointmentDate >= today && a.AppointmentDate < tomorrow
                         && a.Status != AppointmentStatus.Cancelled)
                .OrderBy(a => a.AppointmentDate)
                .ToListAsync();

            // Stocks running low: same rule as the Medicine Stocks page
            var medicines = await _context.Medicines.ToListAsync();
            var low = medicines
                .Where(m => StockLevel(m.Quantity) != "in")
                .OrderBy(m => m.Quantity)
                .ToList();

            // Doctors/staff on duty today
            var dayName = today.ToString("ddd", CultureInfo.InvariantCulture);   // Mon, Tue, ...
            var staff = await _context.Doctors.ToListAsync();
            var onDuty = staff
                .Where(d => d.IsAvailable
                         && (d.OnLeaveUntil == null || d.OnLeaveUntil.Value.Date < today)
                         && (d.DutyDays ?? "")
                                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                                .Contains(dayName, StringComparer.OrdinalIgnoreCase))
                .OrderBy(d => d.StartTime)
                .ThenBy(d => d.FullName)
                .ToList();

            // Active advisories: same number as the "X Active" on the Announcements page
            var announcementsPage = await _announcements.GetPageAsync(null, null, new AnnouncementFormViewModel());

            var model = new DashboardViewModel
            {
                AdminName = User.Identity?.Name ?? "Admin",
                TodayText = today.ToString("dddd, MMMM d, yyyy"),

                PendingAppointments = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending),
                PendingRequests = await _context.AssistanceRequests.CountAsync(r => r.Status == RequestStatus.Pending),

                ActiveAdvisories = announcementsPage.ActiveCount,

                RunningLow = low.Count,
                CriticalLow = low.Count(m => StockLevel(m.Quantity) == "critical"),
                LowStock = low.Select(m => new LowStockItemViewModel
                {
                    Name = m.Name,
                    Quantity = m.Quantity,
                    Unit = string.IsNullOrWhiteSpace(m.Unit) ? "pcs" : m.Unit,
                    IsCritical = StockLevel(m.Quantity) == "critical"
                }).ToList(),

                DoctorsOnDuty = onDuty.Count,
                StaffTotal = staff.Count,
                OnDuty = onDuty.Select(d => new OnDutyItemViewModel
                {
                    Name = d.FullName,
                    Position = d.Position,
                    Room = string.IsNullOrWhiteSpace(d.Room) ? (d.AssignedPurok ?? "No room set") : d.Room,
                    HoursText = HoursText(d.StartTime, d.EndTime)
                }).ToList(),

                TodayCount = todays.Count,
                CompletedToday = todays.Count(a => a.Status == AppointmentStatus.Completed),
                TodayAppointments = todays.Select(a => new DashboardAppointmentItem
                {
                    Id = a.AppointmentId,
                    Code = a.Code,
                    PatientName = a.PatientName,
                    ServiceName = a.Service?.ServiceName ?? "",
                    Room = string.IsNullOrWhiteSpace(a.Doctor?.Room) ? "Room not set" : a.Doctor!.Room!,
                    Start = a.AppointmentDate,
                    TimeSlot = a.TimeSlot,
                    Status = a.Status.ToString()
                }).ToList(),

                Year = today.Year,
                ServedThisYear = await _context.Appointments.CountAsync(a =>
                    a.AppointmentDate >= yearStart && a.AppointmentDate < nextYear
                    && a.Status == AppointmentStatus.Completed),
                AppointmentsThisYear = await _context.Appointments.CountAsync(a =>
                    a.AppointmentDate >= yearStart && a.AppointmentDate < nextYear
                    && a.Status != AppointmentStatus.Cancelled),
                ResidentsTotal = await _context.Users.CountAsync(),

                TimeOptions = BuildTimeOptions()
            };

            return View(model);
        }

        // ---------- APPROVE (same as the Appointments page; Pending only) ----------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var ok = await _appointments.ApproveAsync(id, CurrentAdminId);
            if (ok) TempData["Success"] = "Appointment approved. The patient was notified.";
            else TempData["Error"] = "Only pending appointments can be approved.";
            return RedirectToAction(nameof(Dashboard));
        }

        // ---------- RESCHEDULE (same as the Appointments page; reason required) ----------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Reschedule(int id, DateTime? newDate, string? newTime, string? reason)
        {
            if (newDate == null || !TimeSpan.TryParse(newTime, out var time))
            {
                TempData["Error"] = "Choose a new date and time.";
                return RedirectToAction(nameof(Dashboard));
            }
            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "Write a reason for the patient.";
                return RedirectToAction(nameof(Dashboard));
            }

            var when = newDate.Value.Date.Add(time);

            if (when < DateTime.Now)
            {
                TempData["Error"] = "Pick a future date and time.";
                return RedirectToAction(nameof(Dashboard));
            }
            if (time < OpeningTime || time > LastSlot)
            {
                TempData["Error"] = "Pick a time from 8:00 AM to 4:00 PM.";
                return RedirectToAction(nameof(Dashboard));
            }

            var ok = await _appointments.RescheduleAsync(id, when, CurrentAdminId, reason);
            if (ok) TempData["Success"] = $"Appointment moved to {when:MMM d, yyyy h:mm tt}. The patient was notified with your reason.";
            else TempData["Error"] = "This appointment can't be rescheduled.";
            return RedirectToAction(nameof(Dashboard));
        }

        // ---------- HELPERS ----------
        // 8:00 AM to 4:00 PM, every 30 minutes
        private static List<TimeOptionViewModel> BuildTimeOptions()
        {
            var list = new List<TimeOptionViewModel>();
            for (var t = OpeningTime; t <= LastSlot; t = t.Add(TimeSpan.FromMinutes(30)))
            {
                list.Add(new TimeOptionViewModel
                {
                    Value = t.ToString(@"hh\:mm"),
                    Text = DateTime.Today.Add(t).ToString("h:mm tt")
                });
            }
            return list;
        }

        private static string HoursText(TimeSpan? start, TimeSpan? end)
        {
            if (start == null || end == null) return "Hours not set";
            return $"{DateTime.Today.Add(start.Value):h:mm tt} – {DateTime.Today.Add(end.Value):h:mm tt}";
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