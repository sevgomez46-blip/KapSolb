using KapSolb.Models.Enums;

namespace KapSolb.Services.Interfaces
{
    public interface INotificationService
    {
        // Sends to every resident who turned on advisories in Settings. Returns how many got it.
        Task<int> NotifyAllResidentsAsync(NotificationType type, string title, string message, int? referenceId);

        // Sends to one resident (used by other features later)
        Task NotifyResidentAsync(int userId, NotificationType type, string title, string message, int? referenceId);

        // Removes notifications that point to a deleted item
        Task RemoveForReferenceAsync(NotificationType type, int referenceId);
    }
}