using KapSolb.Models;
using KapSolb.ViewModels;

namespace KapSolb.Services.Interfaces
{
    public interface IAdminAppointmentService
    {
        // Appointments
        Task<AdminAppointmentsViewModel> GetAppointmentsPageAsync(string? search, string? status);
        Task<bool> ApproveAsync(int id, int adminId);
        Task<bool> RescheduleAsync(int id, DateTime newSchedule, int adminId);
        Task<bool> CancelAsync(int id);
        Task<bool> CompleteAsync(int id);
        Task<(bool Ok, string Message)> CreateAsync(NewAppointmentViewModel model, int adminId);

        // Assistance requests
        Task<List<AssistanceRequest>> GetRequestsAsync(string? status);
        Task<bool> MarkReadyAsync(int requestId, int adminId);
        Task<(bool Ok, string Message)> MarkClaimedAsync(int requestId, int adminId);
    }
}