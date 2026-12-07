using KapSolb.Data;
using KapSolb.Models;
using KapSolb.Services.Interfaces;
using KapSolb.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Services
{
    public class ClinicInfoService : IClinicInfoService
    {
        private readonly ApplicationDbContext _context;

        public ClinicInfoService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<FooterContactViewModel> GetFooterAsync()
        {
            ClinicSetting? row = null;
            try
            {
                row = await _context.ClinicSettings
                    .AsNoTracking()
                    .OrderBy(c => c.SettingId)
                    .FirstOrDefaultAsync();
            }
            catch
            {
                // If the database is unreachable the footer still shows the default text
            }

            return new FooterContactViewModel
            {
                OperatingHours = Pick(row?.OperatingHours, ClinicSetting.DefaultHours),
                ContactNumber = Pick(row?.ContactNumber, ClinicSetting.DefaultContactNumber),
                EmergencyNumber = Pick(row?.EmergencyNumber, ClinicSetting.DefaultEmergencyNumber)
            };
        }

        private static string Pick(string? value, string fallback) =>
            string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }
}