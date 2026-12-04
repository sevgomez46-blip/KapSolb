using KapSolb.ViewModels;

namespace KapSolb.Services.Interfaces
{
    public interface IDoctorService
    {
        Task<DoctorsViewModel> GetPageAsync(string? dept, DoctorFormViewModel form);
        Task<Dictionary<string, string>> ValidateNewDoctorAsync(DoctorFormViewModel model);
        Task<string> CreateAsync(DoctorFormViewModel model);
        Task<(bool Ok, string Message)> SaveScheduleAsync(EditScheduleViewModel model);
        Task<(bool Ok, string Message)> ToggleAsync(int id);
        Task<(bool Ok, string Message)> DeleteAsync(int id);
    }
}