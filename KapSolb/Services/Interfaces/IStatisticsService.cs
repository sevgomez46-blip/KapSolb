using KapSolb.ViewModels;

namespace KapSolb.Services.Interfaces
{
    public interface IStatisticsService
    {
        Task<AdminDashboardViewModel> GetDashboardAsync(string adminName);
        Task<StatisticsViewModel> GetStatisticsAsync(string? period, string? department);
    }
}