using KapSolb.ViewModels;

namespace KapSolb.Services.Interfaces
{
    public interface IAnnouncementService
    {
        Task<AnnouncementsViewModel> GetPageAsync(string? search, string? type, AnnouncementFormViewModel form);
        Task<AnnouncementFormViewModel?> GetFormAsync(int id);
        Task<string> CreateAsync(AnnouncementFormViewModel model, int adminId);
        Task<(bool Ok, string Message)> UpdateAsync(AnnouncementFormViewModel model);
        Task<(bool Ok, string Message)> DeleteAsync(int id);
    }
}