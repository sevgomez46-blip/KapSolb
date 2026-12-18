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

        // The only announcement types (filter, form and saved data)
        private static readonly List<string> DefaultTypes = new() { "Advisory", "Event", "Urgent" };

        // Old type names -> current ones
        private static readonly Dictionary<string, string> OldTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Health Advisory"] = "Advisory",
            ["Schedule Update"] = "Event"
        };

        public AnnouncementService(ApplicationDbContext context, INotificationService notifications)
        {
            _context = context;
            _notifications = notifications;
        }

        public async Task<AnnouncementsViewModel> GetPageAsync(string? search, string? type, AnnouncementFormViewModel form)
        {
            await FixOldTypesAsync();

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

            // Only the three real types can be used as a filter
            if (string.IsNullOrWhiteSpace(type) || !DefaultTypes.Contains(type)) type = null;
            if (type != null)
            {
                list = list.Where(a => a.Type == type);
            }

            return new AnnouncementsViewModel
            {
                Items = list.Select(ToCard).ToList(),
                Types = DefaultTypes.ToList(),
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
                Type = CleanType(a.Type),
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
                Type = CleanType(model.Type),
                Message = model.Message.Trim(),
                Schedule = string.IsNullOrWhiteSpace(model.Schedule) ? null : model.Schedule.Trim(),
                Location = string.IsNullOrWhiteSpace(model.Location) ? null : model.Location.Trim(),
                SendSms = model.SendSms,
                PostedBy = adminId,
                PostedAt = DateTime.Now
            };

            _context.Announcements.Add(announcement);
            await _context.SaveChangesAsync();

            // The announcement is already saved. If notifying fails, don't crash the page.
            try
            {
                var sent = await _notifications.NotifyAllResidentsAsync(
                    AnnouncementType, announcement.Title, announcement.Message, announcement.AnnouncementId);

                return $"\"{announcement.Title}\" posted. {sent} resident(s) notified.";
            }
            catch
            {
                return $"\"{announcement.Title}\" posted, but residents could not be notified.";
            }
        }

        public async Task<(bool Ok, string Message)> UpdateAsync(AnnouncementFormViewModel model)
        {
            if (model.Id is null) return (false, "Announcement not found.");

            var announcement = await _context.Announcements.FindAsync(model.Id.Value);
            if (announcement == null) return (false, "Announcement not found.");

            announcement.Title = model.Title.Trim();
            announcement.Type = CleanType(model.Type);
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

        // ================= HELPERS =================

        // "Health Advisory" -> "Advisory", "Schedule Update" -> "Event", anything else unknown -> "Advisory"
        private static string CleanType(string? type)
        {
            var t = (type ?? "").Trim();
            if (OldTypes.TryGetValue(t, out var mapped)) return mapped;
            var match = DefaultTypes.FirstOrDefault(d => d.Equals(t, StringComparison.OrdinalIgnoreCase));
            return match ?? "Advisory";
        }

        // Changes old type names already saved in the database (runs only when there are some)
        private async Task FixOldTypesAsync()
        {
            var oldNames = OldTypes.Keys.ToList();
            var old = await _context.Announcements
                .Where(a => oldNames.Contains(a.Type))
                .ToListAsync();

            if (old.Count == 0) return;

            foreach (var a in old)
            {
                a.Type = CleanType(a.Type);
            }
            await _context.SaveChangesAsync();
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