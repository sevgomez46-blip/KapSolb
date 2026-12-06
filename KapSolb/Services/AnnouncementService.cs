using KapSolb.Data;
using KapSolb.Models;
using KapSolb.Models.Enums;
using KapSolb.Services.Interfaces;
using KapSolb.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Services
{
    public class AnnouncementService : IAnnouncementService
    {
        private readonly ApplicationDbContext _context;
        private readonly INotificationService _notifications;

        private const NotificationType AnnouncementType = NotificationType.Advisory;

        private static readonly List<string> DefaultTypes = new() { "Advisory", "Event", "Urgent" };

        public AnnouncementService(ApplicationDbContext context, INotificationService notifications)
        {
            _context = context;
            _notifications = notifications;
        }

        public async Task<AnnouncementsViewModel> GetPageAsync(string? search, string? type, AnnouncementFormViewModel form)
        {
            var all = await _context.Announcements
                .OrderByDescending(a => a.PostedAt)
                .ToListAsync();

            IEnumerable<Announcement> list = all;

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                list = list.Where(a =>
                    a.Title.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                    a.Message.Contains(s, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(type))
            {
                list = list.Where(a => a.Type == type);
            }

            var types = DefaultTypes
                .Union(all.Select(a => a.Type))
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Distinct()
                .ToList();

            return new AnnouncementsViewModel
            {
                Items = list.Select(ToCard).ToList(),
                Types = types,
                Search = search,
                Type = type,
                ActiveCount = all.Count,
                Form = form
            };
        }

        public async Task<AnnouncementFormViewModel?> GetFormAsync(int id)
        {
            var a = await _context.Announcements.FindAsync(id);
            if (a == null) return null;

            return new AnnouncementFormViewModel
            {
                Id = a.AnnouncementId,
                Title = a.Title,
                Type = a.Type,
                Message = a.Message,
                Schedule = a.Schedule,
                Location = a.Location,
                SendSms = a.SendSms
            };
        }

        public async Task<string> CreateAsync(AnnouncementFormViewModel model, int adminId)
        {
            var announcement = new Announcement
            {
                Title = model.Title.Trim(),
                Type = model.Type.Trim(),
                Message = model.Message.Trim(),
                Schedule = model.Schedule?.Trim(),
                Location = model.Location?.Trim(),
                SendSms = model.SendSms,
                PostedBy = adminId,
                PostedAt = DateTime.Now
            };

            _context.Announcements.Add(announcement);
            await _context.SaveChangesAsync();

            var sent = await _notifications.NotifyAllResidentsAsync(
                AnnouncementType, announcement.Title, announcement.Message, announcement.AnnouncementId);

            return $"\"{announcement.Title}\" posted. {sent} resident(s) notified.";
        }

        public async Task<(bool Ok, string Message)> UpdateAsync(AnnouncementFormViewModel model)
        {
            if (model.Id is null) return (false, "Announcement not found.");

            var announcement = await _context.Announcements.FindAsync(model.Id.Value);
            if (announcement == null) return (false, "Announcement not found.");

            announcement.Title = model.Title.Trim();
            announcement.Type = model.Type.Trim();
            announcement.Message = model.Message.Trim();
            announcement.SendSms = model.SendSms;
            announcement.Schedule = string.IsNullOrWhiteSpace(model.Schedule) ? null : model.Schedule.Trim();
            announcement.Location = string.IsNullOrWhiteSpace(model.Location) ? null : model.Location.Trim();

            await _context.SaveChangesAsync();
            return (true, $"\"{announcement.Title}\" updated.");
        }

        public async Task<(bool Ok, string Message)> DeleteAsync(int id)
        {
            var announcement = await _context.Announcements.FindAsync(id);
            if (announcement == null) return (false, "Announcement not found.");

            await _notifications.RemoveForReferenceAsync(AnnouncementType, id);

            _context.Announcements.Remove(announcement);
            await _context.SaveChangesAsync();
            return (true, $"\"{announcement.Title}\" deleted.");
        }

        private static AnnouncementCardViewModel ToCard(Announcement a)
        {
            return new AnnouncementCardViewModel
            {
                Id = a.AnnouncementId,
                Title = a.Title,
                Type = a.Type,
                Message = a.Message,
                Schedule = a.Schedule,
                Location = a.Location,
                SendSms = a.SendSms,
                Date = a.PostedAt
            };
        }
    }
}