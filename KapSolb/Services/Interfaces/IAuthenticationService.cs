using KapSolb.Models;

namespace KapSolb.Services.Interfaces;

public interface IAuthenticationService
{
    // ---------- Residents ----------
    Task<(bool Success, string Error)> RegisterUserAsync(User user, string password);
    Task<User?> ValidateUserAsync(string emailOrContact, string password);
    Task SignInUserAsync(HttpContext httpContext, User user, bool rememberMe = false);
    Task SignOutUserAsync(HttpContext httpContext);
    Task<bool> ChangeUserPasswordAsync(int userId, string currentPassword, string newPassword);

    // ---------- Admins ----------
    Task<(bool Success, string Error)> RegisterAdminAsync(Admin admin, string password);
    Task<Admin?> ValidateAdminAsync(string emailOrIdNumber, string password);
    Task SignInAdminAsync(HttpContext httpContext, Admin admin, bool rememberMe = false);
    Task SignOutAdminAsync(HttpContext httpContext);

    // Deletes an admin account (keeps their records, removes the link to them).
    // Refuses if it's the only admin left.
    Task<(bool Ok, string Message)> DeleteAdminAsync(int adminId);

    // ---------- Forgot password (accountType = "User" or "Admin") ----------
    Task<bool> SendResetCodeAsync(string email, string accountType);
    Task<bool> VerifyResetCodeAsync(string email, string accountType, string code);
    Task<bool> ResetPasswordAsync(string email, string accountType, string code, string newPassword);
}