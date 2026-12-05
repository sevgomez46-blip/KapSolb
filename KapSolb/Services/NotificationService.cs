using KapSolb.Data;
using KapSolb.Models;
using KapSolb.Models.Enums;
using KapSolb.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Services
{
    public class NotificationService : INotificationService
    {
        private readonly ApplicationDbContext _context;

        public NotificationService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<int> NotifyAllResidentsAsync(NotificationType type, string title, string message, int? referenceId)
        {
            var userIds = await _context.Users
                .Where(u => u.NotifyAdvisories)
                .Select(u => u.UserId)
                .ToListAsync();

            var now = DateTime.Now;
            foreach (var userId in userIds)
            {
                _context.Notifications.Add(new Notification
                {
                    UserId = userId,
                    Type = type,
                    Title = title,
                    Message = message,
                    ReferenceId = referenceId,
                    IsRead = false,
                    CreatedAt = now
                });
            }

            await _context.SaveChangesAsync();
            return userIds.Count;
        }

        public async Task NotifyResidentAsync(int userId, NotificationType type, string title, string message, int? referenceId)
        {
            _context.Notifications.Add(new Notification
            {
                UserId = userId,
                Type = type,
                Title = title,
                Message = message,
                ReferenceId = referenceId,
                IsRead = false,
                CreatedAt = DateTime.Now
            });
            await _context.SaveChangesAsync();
        }

        public async Task RemoveForReferenceAsync(NotificationType type, int referenceId)
        {
            var old = await _context.Notifications
                .Where(n => n.Type == type && n.ReferenceId == referenceId)
                .ToListAsync();

            if (old.Count > 0)
            {
                _context.Notifications.RemoveRange(old);
                await _context.SaveChangesAsync();
            }
        }
    }
}