using KapSolb.ViewModels;

namespace KapSolb.Services.Interfaces
{
    public interface IClinicInfoService
    {
        Task<FooterContactViewModel> GetFooterAsync();
    }
}