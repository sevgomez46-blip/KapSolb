using KapSolb.Models;
using KapSolb.ViewModels;

namespace KapSolb.Services.Interfaces
{
    public interface IStockService
    {
        Task<MedicineStocksViewModel> GetPageAsync(string? search, string? category, string? status,
                                                   StockUpdateViewModel update, NewMedicineViewModel add);
        Task<bool> MedicineExistsAsync(int id);
        Task<bool> NameExistsAsync(string name);
        Task<string> UpdateStockAsync(StockUpdateViewModel model, int adminId);
        Task<string> AddMedicineAsync(NewMedicineViewModel model, int adminId);
        Task<List<StockMovement>> GetMovementsAsync(int medicineId);
    }
}