using System.Globalization;
using System.Security.Claims;
using KapSolb.Data;
using KapSolb.Models.Enums;
using KapSolb.Services;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = AuthenticationService.UserScheme)]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _db;

        public DashboardController(ApplicationDbContext db)
        {
            _db = db;
        }

        private int CurrentUserId =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // GET /Dashboard
        public async Task<IActionResult> Index()
        {
            int userId = CurrentUserId;

            var user = await _db.Users.FindAsync(userId);

            if (user == null)
                return RedirectToAction("Login", "Account");

            // Synchronize missing announcement notifications.
            await NotificationHelper.EnsureAnnouncementNotificationsAsync(
                _db, userId);

            var vm = new UserDashboardViewModel();

            vm.FirstName = user.FirstName;
            vm.FullName = user.FirstName + " " + user.LastName;
            vm.BarangayHealthId = user.BarangayHealthId;

            // Keep unread notifications accessible.
            vm.UnreadNotifications = await _db.Notifications
                .CountAsync(n => n.UserId == userId && !n.IsRead);

            // Respect Dashboard notification preferences.
            vm.LatestAnnouncement = user.NotifyAdvisories
                ? await LatestAnnouncementAsync()
                : null;

            vm.NextAppointment = user.NotifyAppointments
                ? await NextAppointmentAsync(userId)
                : null;

            // Hide the empty banner when both preferences are off.
            ViewData["ShowDashboardNotificationBanners"] =
                user.NotifyAdvisories || user.NotifyAppointments;

            // Other Dashboard information.
            vm.LastBmi = await LastBmiAsync(userId);
            vm.LatestCalories = await LatestCaloriesAsync(userId);
            vm.TriviaHighestScore = await HighestScoreAsync(userId);
            vm.TriviaStreak = await TriviaStreakAsync(userId);
            vm.DoctorsOnDuty = await DoctorsOnDutyAsync();

            return View(vm);
        }

        // Latest announcement
        private async Task<DashboardAnnouncementViewModel?> LatestAnnouncementAsync()
        {
            var a = await _db.Announcements
                .OrderByDescending(x => x.PostedAt)
                .FirstOrDefaultAsync();

            if (a == null)
                return null;

            var vm = new DashboardAnnouncementViewModel();

            vm.Title = a.Title;
            vm.Type = a.Type;
            vm.Message = a.Message;
            vm.Schedule = a.Schedule;
            vm.Location = a.Location;
            vm.PostedAt = a.PostedAt;

            return vm;
        }

        // Earliest upcoming confirmed appointment only
        private async Task<DashboardAppointmentViewModel?> NextAppointmentAsync(int userId)
        {
            DateTime today = DateTime.Today;

            var a = await _db.Appointments
                .Include(x => x.Service)
                .Where(x =>
                    x.UserId == userId &&
                    x.AppointmentDate >= today &&
                    x.Status == AppointmentStatus.Confirmed)
                .OrderBy(x => x.AppointmentDate)
                .FirstOrDefaultAsync();

            if (a == null)
                return null;

            var vm = new DashboardAppointmentViewModel();

            vm.Id = a.AppointmentId;
            vm.Code = a.Code;

            vm.Service = a.Service == null
                ? ""
                : a.Service.ServiceName;

            vm.Date = a.AppointmentDate;
            vm.TimeSlot = a.TimeSlot;
            vm.Status = a.Status.ToString();

            return vm;
        }

        private async Task<DashboardBmiViewModel?> LastBmiAsync(int userId)
        {
            var b = await _db.BmiRecords
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.RecordedAt)
                .FirstOrDefaultAsync();

            if (b == null)
                return null;

            var vm = new DashboardBmiViewModel();

            vm.Bmi = b.BmiValue;
            vm.Status = b.Status;
            vm.Date = b.RecordedAt.ToString("MMM d, yyyy");

            return vm;
        }

        private async Task<DashboardCalorieViewModel?> LatestCaloriesAsync(int userId)
        {
            var c = await _db.CalorieRecords
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.RecordedAt)
                .FirstOrDefaultAsync();

            if (c == null)
                return null;

            var vm = new DashboardCalorieViewModel();

            vm.DailyFoodGoal = c.DailyFoodGoal;
            vm.DailyBurn = c.DailyBurn;
            vm.WeeksToGoal = c.WeeksToGoal;
            vm.Date = c.RecordedAt.ToString("MMM d, yyyy");

            return vm;
        }

        private async Task<int> HighestScoreAsync(int userId)
        {
            int? best = await _db.TriviaScores
                .Where(s => s.UserId == userId)
                .MaxAsync(s => (int?)s.Score);

            return best ?? 0;
        }

        // Same streak rule as the Trivia page.
        private async Task<int> TriviaStreakAsync(int userId)
        {
            var days = await _db.TriviaScores
                .Where(s => s.UserId == userId)
                .Select(s => s.PlayedAt.Date)
                .Distinct()
                .ToListAsync();

            var played = new HashSet<DateTime>(days);

            DateTime day = DateTime.Today;

            if (!played.Contains(day))
                day = day.AddDays(-1);

            int streak = 0;

            while (played.Contains(day))
            {
                streak++;
                day = day.AddDays(-1);
            }

            return streak;
        }

        // Available doctors who are on duty today.
        private async Task<List<DashboardDoctorViewModel>> DoctorsOnDutyAsync()
        {
            // BE-23: Philippine date, same clock as notifications
            DateTime today = DateTime.UtcNow.AddHours(8).Date;

            string dayName = today.ToString(
                "ddd",
                CultureInfo.InvariantCulture);

            var doctors = await _db.Doctors
                .Include(d => d.Department)
                .Where(d => d.IsAvailable)
                .Where(d =>
                    d.OnLeaveUntil == null ||
                    d.OnLeaveUntil < today)
                .ToListAsync();

            var result = new List<DashboardDoctorViewModel>();

            foreach (var d in doctors)
            {
                if (!IsDutyDay(d.DutyDays, dayName))
                {
                    continue;
                }

                var vm = new DashboardDoctorViewModel();

                vm.Name = d.FullName;
                vm.Position = d.Position;

                vm.Department = d.Department == null
                    ? ""
                    : d.Department.Name;

                vm.Room = d.Room;
                vm.Hours = HoursText(d.StartTime, d.EndTime);

                result.Add(vm);
            }

            return result;
        }

        // BE-23: accepts "Mon, Wed" and "Monday, Wednesday"
        // (compares the first 3 letters of each day)
        private static bool IsDutyDay(string? dutyDays, string dayName)
        {
            return (dutyDays ?? "")
                .Split(new[] { ',', ';', '/' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim())
                .Where(x => x.Length >= 3)
                .Any(x => x.Substring(0, 3)
                    .Equals(dayName, StringComparison.OrdinalIgnoreCase));
        }

        private static string HoursText(TimeSpan? start, TimeSpan? end)
        {
            if (start == null || end == null)
                return "";

            string s = DateTime.Today
                .Add(start.Value)
                .ToString("h:mm tt");

            string e = DateTime.Today
                .Add(end.Value)
                .ToString("h:mm tt");

            return s + " - " + e;
        }
    }
}