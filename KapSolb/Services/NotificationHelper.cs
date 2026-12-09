using System.Threading;
using KapSolb.Data;
using KapSolb.Models;
using KapSolb.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Services
{
    public static class NotificationHelper
    {
        private static readonly SemaphoreSlim SyncLock =
            new SemaphoreSlim(1, 1);

        private static DateTime PhilippineNow =>
            DateTime.UtcNow.AddHours(8);

        // Save transaction notifications to resident history.
        // The caller must save database changes.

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

            db.Notifications.Add(new Notification
            {
                UserId = userId,
                Type = type,
                Title = Cut(title, 100),
                Message = Cut(message, 300),
                ReferenceId = referenceId,
                IsRead = false,
                CreatedAt = PhilippineNow
            });
        }

        // Synchronize announcements and reminders.

        public static async Task EnsureAnnouncementNotificationsAsync(
            ApplicationDbContext db,
            int userId)
        {
            await SyncLock.WaitAsync();

            try
            {
                var user = await db.Users.FindAsync(userId);

                if (user == null)
                    return;

                var announcements = await db.Announcements
                    .OrderBy(a => a.PostedAt)
                    .ToListAsync();

                var existing = await db.Notifications
                    .Where(n =>
                        n.UserId == userId &&
                        n.Type == NotificationType.Advisory)
                    .ToListAsync();

                bool changed = false;

                foreach (var a in announcements)
                {
                    if (existing.Any(n =>
                        n.ReferenceId == a.AnnouncementId))
                    {
                        continue;
                    }

                    string title = Cut(a.Title, 100);
                    string message = Cut(a.Message, 300);

                    var legacy = existing.FirstOrDefault(n =>
                        (n.ReferenceId == null ||
                         n.ReferenceId == 0) &&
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

                await GenerateRemindersAsync(db, user);
            }
            finally
            {
                SyncLock.Release();
            }
        }

        // Generate reminders independently of announcements.

        public static async Task EnsureReminderNotificationsAsync(
            ApplicationDbContext db,
            int userId)
        {
            await SyncLock.WaitAsync();

            try
            {
                var user = await db.Users.FindAsync(userId);

                if (user != null)
                {
                    await GenerateRemindersAsync(db, user);
                }
            }
            finally
            {
                SyncLock.Release();
            }
        }

        private static async Task GenerateRemindersAsync(
            ApplicationDbContext db,
            User user)
        {
            DateTime now = PhilippineNow;
            DateTime today = now.Date;
            DateTime tomorrow = today.AddDays(1);
            DateTime cutoff = today.AddDays(2);

            int userId = user.UserId;

            // 1. Upcoming appointment reminders

            if (user.NotifyAppointments)
            {
                var appointments = await db.Appointments
                    .AsNoTracking()
                    .Where(a =>
                        a.UserId == userId &&
                        a.AppointmentDate >= today &&
                        a.AppointmentDate < cutoff &&
                        (
                            a.Status == AppointmentStatus.Confirmed ||
                            a.Status == AppointmentStatus.Rescheduled
                        ))
                    .ToListAsync();

                foreach (var appointment in appointments)
                {
                    bool isToday =
                        appointment.AppointmentDate.Date == today;

                    if (isToday &&
                        IsPastSlot(appointment.TimeSlot, now.TimeOfDay))
                    {
                        continue;
                    }

                    string title = isToday
                        ? "Appointment reminder today"
                        : "Appointment reminder tomorrow";

                    string message =
                        $"Appointment {appointment.Code}: " +
                        $"{appointment.AppointmentDate:MMM d, yyyy}, " +
                        $"{appointment.TimeSlot}. " +
                        "Please bring your Barangay Health ID, " +
                        "appointment reference and relevant medical records. " +
                        "Check My Appointments for the latest schedule.";

                    await AddReminderOnceAsync(
                        db,
                        userId,
                        NotificationType.Appointment,
                        title,
                        message,
                        appointment.AppointmentId,
                        now);
                }
            }

            // 2. Medicine and assistance pickup reminders

            if (user.NotifyMedicine)
            {
                var requests = await db.AssistanceRequests
                    .AsNoTracking()
                    .Where(r =>
                        r.UserId == userId &&
                        r.Status == RequestStatus.ReadyForPickup &&
                        r.ClaimDate >= today &&
                        r.ClaimDate < cutoff)
                    .ToListAsync();

                foreach (var request in requests)
                {
                    bool isToday = request.ClaimDate.Date == today;

                    if (isToday &&
                        IsPastSlot(request.PickupTimeSlot, now.TimeOfDay))
                    {
                        continue;
                    }

                    string title = isToday
                        ? "Pickup reminder today"
                        : "Pickup reminder tomorrow";

                    string pickupTime =
                        request.PickupTimeSlot ?? "Not specified";

                    string message =
                        $"Request {request.Code} is ready for pickup. " +
                        $"Preferred date: {request.ClaimDate:MMM d, yyyy}. " +
                        $"Preferred time: {pickupTime}. " +
                        "Bring your Barangay Health ID and request reference.";

                    await AddReminderOnceAsync(
                        db,
                        userId,
                        NotificationType.Medicine,
                        title,
                        message,
                        request.RequestId,
                        now);
                }
            }

            // 3. Daily trivia reminder

            if (user.NotifyTrivia)
            {
                bool completed = await db.TriviaDailyAttempts
                    .AnyAsync(a =>
                        a.UserId == userId &&
                        a.PlayDay == today &&
                        a.IsFinished);

                // Respect older scores recorded before FE-16.

                if (!completed)
                {
                    completed = await db.TriviaScores
                        .AnyAsync(s =>
                            s.UserId == userId &&
                            s.PlayedAt >= today &&
                            s.PlayedAt < tomorrow);
                }

                bool questionsAvailable =
                    await db.TriviaQuestions.AnyAsync();

                if (!completed && questionsAvailable)
                {
                    await AddReminderOnceAsync(
                        db,
                        userId,
                        NotificationType.Trivia,
                        "Daily Trivia Reminder",
                        "Today's BarangayCare Trivia is available! " +
                        "Complete your daily questions and keep " +
                        "your streak alive.",
                        null,
                        now);
                }
            }

            await db.SaveChangesAsync();
        }

        // Prevent duplicate reminders for the same event and day.

        private static async Task AddReminderOnceAsync(
            ApplicationDbContext db,
            int userId,
            NotificationType type,
            string title,
            string message,
            int? referenceId,
            DateTime now)
        {
            string cleanTitle = Cut(title, 100);
            string cleanMessage = Cut(message, 300);

            DateTime day = now.Date;
            DateTime nextDay = day.AddDays(1);

            bool exists = await db.Notifications.AnyAsync(n =>
                n.UserId == userId &&
                n.Type == type &&
                n.Title == cleanTitle &&
                n.Message == cleanMessage &&
                n.ReferenceId == referenceId &&
                n.CreatedAt >= day &&
                n.CreatedAt < nextDay);

            if (exists)
                return;

            bool pending = db.Notifications.Local.Any(n =>
                n.UserId == userId &&
                n.Type == type &&
                n.Title == cleanTitle &&
                n.Message == cleanMessage &&
                n.ReferenceId == referenceId &&
                n.CreatedAt.Date == day);

            if (pending)
                return;

            db.Notifications.Add(new Notification
            {
                UserId = userId,
                Type = type,
                Title = cleanTitle,
                Message = cleanMessage,
                ReferenceId = referenceId,
                IsRead = false,
                CreatedAt = now
            });
        }

        private static bool IsPastSlot(
            string? slot,
            TimeSpan now)
        {
            if (string.IsNullOrWhiteSpace(slot))
                return false;

            if (slot.StartsWith(
                "Morning",
                StringComparison.OrdinalIgnoreCase))
            {
                return now >= new TimeSpan(11, 0, 0);
            }

            if (slot.StartsWith(
                "Afternoon",
                StringComparison.OrdinalIgnoreCase))
            {
                return now >= new TimeSpan(16, 0, 0);
            }

            return false;
        }

        private static string Cut(string? text, int max)
        {
            text ??= "";

            return text.Length <= max
                ? text
                : text.Substring(0, max);
        }
    }
}