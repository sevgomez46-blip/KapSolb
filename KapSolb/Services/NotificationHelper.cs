using System.Threading;
using KapSolb.Data;
using KapSolb.Models;
using KapSolb.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Services
{
    public static class NotificationHelper
    {
        private static readonly SemaphoreSlim AnnouncementSyncLock =
            new SemaphoreSlim(1, 1);

        // Always save notifications to the resident's history.
        public static async Task AddAsync(
            ApplicationDbContext db,
            int userId,
            NotificationType type,
            string title,
            string message,
            int? referenceId = null)
        {
            var user = await db.Users.FindAsync(userId);

            if (user == null)
                return;

            var n = new Notification
            {
                UserId = userId,
                Type = type,
                Title = Cut(title, 100),
                Message = Cut(message, 300),
                ReferenceId = referenceId,
                IsRead = false,
                CreatedAt = DateTime.Now
            };

            db.Notifications.Add(n);
        }

        // Add missing announcements to the resident's notifications.
        public static async Task EnsureAnnouncementNotificationsAsync(
            ApplicationDbContext db,
            int userId)
        {
            await AnnouncementSyncLock.WaitAsync();

            try
            {
                var user = await db.Users.FindAsync(userId);

                if (user == null)
                    return;

                var announcements = await db.Announcements
                    .OrderBy(a => a.PostedAt)
                    .ToListAsync();

                var existing = await db.Notifications
                    .Where(n => n.UserId == userId &&
                                n.Type == NotificationType.Advisory)
                    .ToListAsync();

                bool changed = false;

                foreach (var a in announcements)
                {
                    // Skip announcements that already have a notification.
                    if (existing.Any(n =>
                        n.ReferenceId == a.AnnouncementId))
                    {
                        continue;
                    }

                    string title = Cut(a.Title, 100);
                    string message = Cut(a.Message, 300);

                    // Connect an older matching notification
                    // instead of creating another copy.
                    var legacy = existing.FirstOrDefault(n =>
                        (n.ReferenceId == null || n.ReferenceId == 0) &&
                        n.Title == title &&
                        n.Message == message);

                    if (legacy != null)
                    {
                        legacy.ReferenceId = a.AnnouncementId;
                        changed = true;
                        continue;
                    }

                    var notification = new Notification
                    {
                        UserId = userId,
                        Type = NotificationType.Advisory,
                        Title = title,
                        Message = message,
                        ReferenceId = a.AnnouncementId,
                        IsRead = false,
                        CreatedAt = a.PostedAt
                    };

                    db.Notifications.Add(notification);
                    existing.Add(notification);

                    changed = true;
                }

                if (changed)
                {
                    await db.SaveChangesAsync();
                }
            }
            finally
            {
                AnnouncementSyncLock.Release();
            }
        }

        private static string Cut(string text, int max)
        {
            return text.Length <= max
                ? text
                : text.Substring(0, max);
        }
    }
}