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

        // GET /Notifications?type=Appointment
        public async Task<IActionResult> Index(string? type)
        {
            int userId = CurrentUserId;

            // Synchronize missing announcement notifications.
            await NotificationHelper.EnsureAnnouncementNotificationsAsync(
                _db, userId);

            var query = _db.Notifications
                .Where(n => n.UserId == userId);

            NotificationType parsed;

            bool hasFilter = Enum.TryParse(type, true, out parsed)
                && Enum.IsDefined(typeof(NotificationType), parsed);

            if (hasFilter && parsed == NotificationType.Appointment)
            {
                // Medicine alerts also appear under Appointments.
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

            var vm = new NotificationsPageViewModel();

            vm.SelectedType = hasFilter
                ? parsed.ToString()
                : null;

            vm.UnreadCount = await _db.Notifications
                .CountAsync(n => n.UserId == userId && !n.IsRead);

            vm.TotalCount = await _db.Notifications
                .CountAsync(n => n.UserId == userId);

            foreach (var n in list)
            {
                var item = new NotificationItemViewModel();

                item.Id = n.NotificationId;
                item.Type = n.Type.ToString();
                item.Title = n.Title;
                item.Message = n.Message;
                item.IsRead = n.IsRead;
                item.CreatedAt = n.CreatedAt;
                item.TimeAgo = TimeAgo(n.CreatedAt);
                item.ReferenceId = n.ReferenceId;

                vm.Items.Add(item);
            }

            return View(vm);
        }

        // POST /Notifications/OpenDetails/5
        // Open notification details and mark it as read.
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

            // Retrieve the original announcement if available.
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
                NotificationType.Appointment => "Appointment",

                NotificationType.Medicine => "Medicine & Assistance",

                NotificationType.Advisory =>
                    announcement?.Type ?? "Health Advisory",

                NotificationType.Trivia => "Trivia and Reminders",

                _ => n.Type.ToString()
            };

            // Health advisories do not need schedule or location.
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

            // Link related appointment or request details.
            string? relatedUrl = null;

            if (referenceId > 0)
            {
                if (n.Type == NotificationType.Appointment)
                {
                    relatedUrl = Url.Action(
                        "Details",
                        "Appointments",
                        new { id = referenceId });
                }
                else if (n.Type == NotificationType.Medicine)
                {
                    relatedUrl = Url.Action(
                        "Details",
                        "Requests",
                        new { id = referenceId });
                }
            }

            // Mark only this notification as read.
            if (!n.IsRead)
            {
                n.IsRead = true;

                await _db.SaveChangesAsync();
            }

            int unreadCount = await _db.Notifications
                .CountAsync(x =>
                    x.UserId == userId &&
                    !x.IsRead);

            // Return the information for the notification modal.
            return Json(new
            {
                title = announcement?.Title ?? n.Title,

                message = announcement?.Message ?? n.Message,

                category = category,

                posted = (announcement?.PostedAt ?? n.CreatedAt)
                    .ToString("MMM d, yyyy h:mm tt"),

                schedule = isAdvisory
                    ? null
                    : announcement?.Schedule,

                location = isAdvisory
                    ? null
                    : announcement?.Location,

                relatedUrl = relatedUrl,

                unreadCount = unreadCount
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

        private static string TimeAgo(DateTime when)
        {
            TimeSpan diff = DateTime.Now - when;

            if (diff.TotalMinutes < 1)
                return "Just now";

            if (diff.TotalMinutes < 60)
                return $"{(int)diff.TotalMinutes} min ago";

            if (diff.TotalHours < 24)
                return $"{(int)diff.TotalHours} hr ago";

            if (diff.TotalDays < 7)
                return $"{(int)diff.TotalDays} days ago";

            return when.ToString("MMM d, yyyy");
        }
    }
}