using KapSolb.Data;
using KapSolb.Models;
using KapSolb.Services.Interfaces;
using KapSolb.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Services
{
    public class StockService : IStockService
    {
        private readonly ApplicationDbContext _context;

        private static readonly List<string> DefaultCategories = new()
        {
            "Maintenance", "Antibiotics", "Vitamins", "Emergency"
        };

        public StockService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<MedicineStocksViewModel> GetPageAsync(string? search, string? category, string? status,
                                                                StockUpdateViewModel update, NewMedicineViewModel add)
        {
            var medicines = await _context.Medicines.OrderBy(m => m.Name).ToListAsync();

            var all = medicines.Select(m => new StockRowViewModel
            {
                Id = m.MedicineId,
                Name = m.Name,
                Category = m.Category,
                Quantity = m.Quantity,
                MaxQuantity = Math.Max(500, m.Quantity),
                ExpiryDate = m.ExpiryDate
            }).ToList();

            IEnumerable<StockRowViewModel> rows = all;

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                rows = rows.Where(m => m.Name.Contains(s, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                rows = rows.Where(m => m.Category == category);
            }

            // Clicked stat card: Critical, Low Stock, In Stock or Expiring Soon
            var filter = NormalizeStatus(status);
            if (filter == "expiring")
            {
                rows = rows.Where(m => m.IsExpiringSoon);
            }
            else if (filter != null)
            {
                rows = rows.Where(m => m.StatusKey == filter);
            }

            var categories = DefaultCategories
                .Union(medicines.Select(m => m.Category))
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Distinct()
                .OrderBy(c => c)
                .ToList();

            return new MedicineStocksViewModel
            {
                Rows = rows.ToList(),
                AllMedicines = all,
                CriticalCount = all.Count(m => m.StatusKey == "critical"),
                LowCount = all.Count(m => m.StatusKey == "low"),
                InStockCount = all.Count(m => m.StatusKey == "in"),
                ExpiringCount = all.Count(m => m.IsExpiringSoon),
                Search = search,
                Category = category,
                StatusFilter = filter,
                Categories = categories,
                UpdateStock = update,
                NewMedicine = add,
                LastSync = medicines.Any() ? medicines.Max(m => m.UpdatedAt) : DateTime.Now
            };
        }

        public async Task<bool> MedicineExistsAsync(int id)
        {
            return await _context.Medicines.AnyAsync(m => m.MedicineId == id);
        }

        public async Task<bool> NameExistsAsync(string name)
        {
            var n = name.Trim().ToLower();
            return await _context.Medicines.AnyAsync(m => m.Name.ToLower() == n);
        }

        public async Task<string> UpdateStockAsync(StockUpdateViewModel model, int adminId)
        {
            var med = (await _context.Medicines.FindAsync(model.MedicineId!.Value))!;
            var newQty = model.Quantity!.Value;
            var change = newQty - med.Quantity;

            med.Quantity = newQty;
            med.ExpiryDate = model.ExpiryDate!.Value;
            med.UpdatedAt = DateTime.Now;

            if (change != 0)
            {
                _context.StockMovements.Add(new StockMovement
                {
                    MedicineId = med.MedicineId,
                    ChangeQty = change,
                    Reason = change > 0 ? "Restock" : "Stock correction",
                    AdminId = adminId,
                    CreatedAt = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();
            return $"{med.Name} updated to {med.Quantity} pcs.";
        }

        public async Task<string> AddMedicineAsync(NewMedicineViewModel model, int adminId)
        {
            var med = new Medicine
            {
                Name = model.Name.Trim(),
                Category = model.Category,
                Quantity = model.Quantity!.Value,
                Unit = "pcs",
                ExpiryDate = model.ExpiryDate!.Value,
                LowStockLevel = 100,
                UpdatedAt = DateTime.Now
            };
            _context.Medicines.Add(med);
            await _context.SaveChangesAsync();

            if (med.Quantity > 0)
            {
                _context.StockMovements.Add(new StockMovement
                {
                    MedicineId = med.MedicineId,
                    ChangeQty = med.Quantity,
                    Reason = "Initial stock",
                    AdminId = adminId,
                    CreatedAt = DateTime.Now
                });
                await _context.SaveChangesAsync();
            }

            return $"{med.Name} added to the inventory.";
        }

        public async Task<List<StockMovement>> GetMovementsAsync(int medicineId)
        {
            return await _context.StockMovements
                .Where(s => s.MedicineId == medicineId)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();
        }

        // "Critical" -> "critical", anything unknown -> null (show all)
        private static string? NormalizeStatus(string? status) => status?.Trim().ToLower() switch
        {
            "critical" => "critical",
            "low" => "low",
            "in" => "in",
            "expiring" => "expiring",
            _ => null
        };
    }
}