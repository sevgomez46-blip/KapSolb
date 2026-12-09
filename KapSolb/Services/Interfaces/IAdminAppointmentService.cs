using KapSolb.Models;
using KapSolb.ViewModels;

namespace KapSolb.Services.Interfaces
{
    public interface IAdminAppointmentService
    {
        Task<AdminAppointmentsViewModel> GetAppointmentsPageAsync(string? search, string? status);
        Task<bool> ApproveAsync(int id, int adminId);
        Task<bool> RescheduleAsync(int id, DateTime newDate, string timeSlot, int adminId, string reason);
        Task<bool> CancelAsync(int id, int adminId, string reason);
        Task<bool> CompleteAsync(int id);
        Task<(bool Ok, string Message)> CreateAsync(NewAppointmentViewModel model, int adminId);

        Task<List<AssistanceRequest>> GetRequestsAsync(string? status);
        Task<AdminRequestsPageViewModel> GetRequestsPageAsync(string? status, string? type);
        Task<(bool Ok, string Message)> AddRequestItemAsync(int requestId, int medicineId, int quantity);
        Task<(bool Ok, string Message)> UpdateRequestItemAsync(int requestItemId, int quantity);
        Task<(bool Ok, string Message)> RemoveRequestItemAsync(int requestItemId);
        Task<(bool Ok, string Message)> RejectRequestAsync(int requestId, int adminId, string? reason);
        Task<bool> MarkReadyAsync(int requestId, int adminId);
        Task<(bool Ok, string Message)> MarkClaimedAsync(int requestId, int adminId);
        Task<(bool Ok, string Message)> MarkNotClaimedAsync(int requestId, int adminId, string? reason);
    }
}