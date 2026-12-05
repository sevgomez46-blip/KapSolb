using KapSolb.Data;
using KapSolb.Models;
using KapSolb.Models.Enums;

namespace KapSolb.Services
{
    public static class NotificationHelper
    {
        // Adds a notification if the resident has this type turned on in Settings.
        // The caller must still call SaveChangesAsync().
        public static async Task AddAsync(ApplicationDbContext db, int userId,
            NotificationType type, string title, string message, int? referenceId = null)
        {
            var user = await db.Users.FindAsync(userId);
            if (user == null) return;

            bool wanted = true;
            if (type == NotificationType.Appointment) wanted = user.NotifyAppointments;
            if (type == NotificationType.Medicine) wanted = user.NotifyMedicine;
            if (type == NotificationType.Advisory) wanted = user.NotifyAdvisories;
            if (type == NotificationType.Trivia) wanted = user.NotifyTrivia;

            if (!wanted) return;

            var n = new Notification();
            n.UserId = userId;
            n.Type = type;
            n.Title = Cut(title, 100);
            n.Message = Cut(message, 300);
            n.ReferenceId = referenceId;
            n.IsRead = false;
            n.CreatedAt = DateTime.Now;

            db.Notifications.Add(n);
        }

        private static string Cut(string text, int max)
        {
            return text.Length <= max ? text : text.Substring(0, max);
        }
    }
}