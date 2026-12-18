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
    public class NotificationsController : Controller
    {
        private readonly ApplicationDbContext _db;

        public NotificationsController(ApplicationDbContext db)
        {
            _db = db;
        }

        private int CurrentUserId =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // GET /Notifications

        public async Task<IActionResult> Index(string? type)
        {
            int userId = CurrentUserId;

            await NotificationHelper
                .EnsureAnnouncementNotificationsAsync(_db, userId);

            var query = _db.Notifications
                .Where(n => n.UserId == userId);

            NotificationType parsed;

            bool hasFilter =
                Enum.TryParse(type, true, out parsed) &&
                Enum.IsDefined(typeof(NotificationType), parsed);

            if (hasFilter &&
                parsed == NotificationType.Appointment)
            {
                query = query.Where(n =>
                    n.Type == NotificationType.Appointment ||
                    n.Type == NotificationType.Medicine);
            }
            else if (hasFilter)
            {
                query = query.Where(n => n.Type == parsed);
            }

            var list = await query
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            var vm = new NotificationsPageViewModel
            {
                SelectedType = hasFilter
                    ? parsed.ToString()
                    : null,

                UnreadCount = await _db.Notifications
                    .CountAsync(n =>
                        n.UserId == userId && !n.IsRead),

                TotalCount = await _db.Notifications
                    .CountAsync(n => n.UserId == userId)
            };

            foreach (var n in list)
            {
                vm.Items.Add(new NotificationItemViewModel
                {
                    Id = n.NotificationId,
                    Type = n.Type.ToString(),
                    Title = n.Title,
                    Message = n.Message,
                    IsRead = n.IsRead,
                    CreatedAt = n.CreatedAt,
                    TimeAgo = TimeAgo(n.CreatedAt),
                    ReferenceId = n.ReferenceId
                });
            }

            return View(vm);
        }

        // POST /Notifications/OpenDetails/5

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> OpenDetails(int id)
        {
            int userId = CurrentUserId;

            var n = await _db.Notifications
                .FirstOrDefaultAsync(x =>
                    x.NotificationId == id &&
                    x.UserId == userId);

            if (n == null)
                return NotFound();

            int referenceId = n.ReferenceId ?? 0;

            var announcement =
                n.Type == NotificationType.Advisory &&
                referenceId > 0
                ? await _db.Announcements
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a =>
                        a.AnnouncementId == referenceId)
                : null;

            string category = n.Type switch
            {
                NotificationType.Appointment =>
                    "Appointment",

                NotificationType.Medicine =>
                    "Medicine & Assistance",

                NotificationType.Advisory =>
                    announcement?.Type ?? "Health Advisory",

                NotificationType.Trivia =>
                    "Trivia and Reminders",

                _ => n.Type.ToString()
            };

            bool isAppointment =
                n.Type == NotificationType.Appointment;

            bool isRequest =
                n.Type == NotificationType.Medicine;

            bool isAdvisory =
                string.Equals(
                    category,
                    "Health Advisory",
                    StringComparison.OrdinalIgnoreCase)
                ||
                string.Equals(
                    category,
                    "Advisory",
                    StringComparison.OrdinalIgnoreCase);

            // Use the original notification event.
            // Never replace it with the current appointment status.

            string? eventStatus = null;
            string? reminder = null;

            if (isAppointment || isRequest)
            {
                eventStatus = GetEventStatus(n.Title);

                if (isAppointment &&
                    eventStatus == "Confirmed")
                {
                    reminder =
                        "Please bring your Barangay Health ID, " +
                        "appointment reference, and any relevant " +
                        "medical records or prescriptions. " +
                        "Check My Appointments for your latest " +
                        "schedule before visiting the health center.";
                }

                if (isAppointment &&
                    eventStatus == "Rescheduled")
                {
                    reminder =
                        "Please review the proposed schedule " +
                        "in My Appointments.";
                }

                if (isRequest &&
                    eventStatus == "Ready for Pickup")
                {
                    reminder =
                        "Please bring your Barangay Health ID " +
                        "and request reference. Check your latest " +
                        "pickup instructions before visiting.";
                }

                if (eventStatus == "Pending")
                {
                    reminder =
                        "This notification records the original " +
                        "submission. Wait for confirmation from " +
                        "the health center and check My Appointments " +
                        "for the latest status.";
                }
            }

            // Mark this notification as read.

            if (!n.IsRead)
            {
                n.IsRead = true;

                await _db.SaveChangesAsync();
            }

            int unreadCount = await _db.Notifications
                .CountAsync(x =>
                    x.UserId == userId &&
                    !x.IsRead);

            string message =
                announcement?.Message ?? n.Message;

            if (!string.IsNullOrWhiteSpace(reminder))
            {
                message += "\n\nReminder: " + reminder;
            }

            // Do not automatically insert live appointment details
            // inside a historical notification.

            string? relatedUrl = null;

            string? relatedPageUrl =
                isAppointment || isRequest
                    ? Url.Action("Mine", "Appointments")
                    : null;

            return Json(new
            {
                title = announcement?.Title ?? n.Title,

                message,

                category,

                eventStatus,

                posted = (announcement?.PostedAt ?? n.CreatedAt)
                    .ToString("MMM d, yyyy h:mm tt"),

                schedule = isAdvisory
                    ? null
                    : announcement?.Schedule,

                location = isAdvisory
                    ? null
                    : announcement?.Location,

                relatedUrl,

                relatedPageUrl,

                unreadCount
            });
        }

        // POST /Notifications/MarkRead/5

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkRead(
            int id, string? type)
        {
            int userId = CurrentUserId;

            var n = await _db.Notifications
                .FirstOrDefaultAsync(x =>
                    x.NotificationId == id &&
                    x.UserId == userId);

            if (n == null)
                return NotFound();

            n.IsRead = true;

            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Index), new { type });
        }

        // POST /Notifications/MarkAllRead

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllRead(string? type)
        {
            int userId = CurrentUserId;

            await _db.Notifications
                .Where(n =>
                    n.UserId == userId &&
                    !n.IsRead)
                .ExecuteUpdateAsync(s =>
                    s.SetProperty(n => n.IsRead, true));

            TempData["Success"] =
                "All notifications marked as read.";

            return RedirectToAction(nameof(Index), new { type });
        }

        // Identify the historical notification event.

        private static string? GetEventStatus(string title)
        {
            string text = (title ?? "")
                .Trim()
                .ToLowerInvariant();

            if (text.Contains("rescheduled"))
                return "Rescheduled";

            if (text.Contains("cancelled") ||
                text.Contains("canceled"))
                return "Cancelled";

            if (text.Contains("rejected"))
                return "Rejected";

            if (text.Contains("ready") &&
                text.Contains("pickup"))
                return "Ready for Pickup";

            if (text.Contains("claimed"))
                return "Claimed";

            if (text.Contains("completed"))
                return "Completed";

            if (text.Contains("confirmed") ||
                text.Contains("approved"))
                return "Confirmed";

            if (text.Contains("pending") ||
                text.Contains("booked") ||
                text.Contains("submitted"))
                return "Pending";

            return null;
        }

        private static string TimeAgo(DateTime when)
        {
            // Same clock as NotificationHelper (Philippine time)
            TimeSpan diff = DateTime.UtcNow.AddHours(8) - when;

            if (diff.TotalMinutes < 1)
                return "Just now";

            if (diff.TotalMinutes < 60)
                return Ago((int)diff.TotalMinutes, "min");

            if (diff.TotalHours < 24)
                return Ago((int)diff.TotalHours, "hr");

            if (diff.TotalDays < 7)
                return Ago((int)diff.TotalDays, "day");

            if (diff.TotalDays < 30)
                return Ago((int)(diff.TotalDays / 7), "week");

            if (diff.TotalDays < 365)
                return Ago((int)(diff.TotalDays / 30), "month");

            return Ago((int)(diff.TotalDays / 365), "year");
        }

        // "1 day ago", "2 days ago", "1 week ago", "3 months ago"
        private static string Ago(int count, string unit)
        {
            return count == 1
                ? $"1 {unit} ago"
                : $"{count} {unit}s ago";
        }
    }
}