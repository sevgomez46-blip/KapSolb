using System.Security.Claims;
using KapSolb.Data;
using KapSolb.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Services;

// "Interfaces." is written on purpose: ASP.NET Core also has a built-in
// IAuthenticationService, so this avoids a name clash.
public class AuthenticationService : Interfaces.IAuthenticationService
{
    // Use in controllers:
    //   [Authorize(AuthenticationSchemes = AuthenticationService.UserScheme)]
    //   [Authorize(AuthenticationSchemes = AuthenticationService.AdminCookie)]
    public const string UserScheme = "UserCookie";
    public const string AdminCookie = "AdminCookie";

    public const string UserType = "User";
    public const string AdminType = "Admin";

    private readonly ApplicationDbContext _db;
    private readonly Interfaces.IEmailSmsService _emailSms;
    private readonly PasswordHasher<User> _userHasher = new();
    private readonly PasswordHasher<Admin> _adminHasher = new();

    public AuthenticationService(ApplicationDbContext db, Interfaces.IEmailSmsService emailSms)
    {
        _db = db;
        _emailSms = emailSms;
    }

    // =============== RESIDENTS ===============

    public async Task<(bool Success, string Error)> RegisterUserAsync(User user, string password)
    {
        user.Email = user.Email.Trim().ToLower();

        if (await _db.Users.Where(u => u.Email == user.Email).AnyAsync())
            return (false, "This email is already registered.");

        if (await _db.Users.Where(u => u.BarangayHealthId == user.BarangayHealthId).AnyAsync())
            return (false, "This Barangay Health ID is already registered.");

        user.PasswordHash = _userHasher.HashPassword(user, password);
        user.CreatedAt = DateTime.Now;

        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return (true, "");
    }

    public async Task<User?> ValidateUserAsync(string emailOrContact, string password)
    {
        var key = emailOrContact.Trim().ToLower();

        var user = await _db.Users
            .Where(u => u.Email == key || u.ContactNo == key)
            .FirstOrDefaultAsync();
        if (user == null) return null;

        var result = _userHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        return result == PasswordVerificationResult.Failed ? null : user;
    }

    public async Task SignInUserAsync(HttpContext httpContext, User user, bool rememberMe = false)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new Claim(ClaimTypes.Name, user.FirstName + " " + user.LastName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, "Resident"),
            new Claim("HealthId", user.BarangayHealthId)
        };

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, UserScheme));
        await httpContext.SignInAsync(UserScheme, principal,
            new AuthenticationProperties { IsPersistent = rememberMe });
    }

    public Task SignOutUserAsync(HttpContext httpContext)
    {
        return httpContext.SignOutAsync(UserScheme);
    }

    public async Task<bool> ChangeUserPasswordAsync(int userId, string currentPassword, string newPassword)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user == null) return false;

        var check = _userHasher.VerifyHashedPassword(user, user.PasswordHash, currentPassword);
        if (check == PasswordVerificationResult.Failed) return false;

        user.PasswordHash = _userHasher.HashPassword(user, newPassword);
        await _db.SaveChangesAsync();
        return true;
    }

    // =============== ADMINS ===============

    public async Task<(bool Success, string Error)> RegisterAdminAsync(Admin admin, string password)
    {
        admin.Email = admin.Email.Trim().ToLower();

        if (await _db.Admins.Where(a => a.Email == admin.Email).AnyAsync())
            return (false, "This email is already registered.");

        if (await _db.Admins.Where(a => a.IdNumber == admin.IdNumber).AnyAsync())
            return (false, "This ID number is already registered.");

        admin.PasswordHash = _adminHasher.HashPassword(admin, password);
        admin.CreatedAt = DateTime.Now;

        _db.Admins.Add(admin);
        await _db.SaveChangesAsync();
        return (true, "");
    }

    public async Task<Admin?> ValidateAdminAsync(string emailOrIdNumber, string password)
    {
        var key = emailOrIdNumber.Trim().ToLower();

        var admin = await _db.Admins
            .Where(a => a.Email == key || a.IdNumber == key)
            .FirstOrDefaultAsync();
        if (admin == null) return null;

        var result = _adminHasher.VerifyHashedPassword(admin, admin.PasswordHash, password);
        return result == PasswordVerificationResult.Failed ? null : admin;
    }

    public async Task SignInAdminAsync(HttpContext httpContext, Admin admin, bool rememberMe = false)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, admin.AdminId.ToString()),
            new Claim(ClaimTypes.Name, admin.FirstName + " " + admin.LastName),
            new Claim(ClaimTypes.Email, admin.Email),
            new Claim(ClaimTypes.Role, "Admin"),
            new Claim("IdNumber", admin.IdNumber)
        };

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, AdminCookie));
        await httpContext.SignInAsync(AdminCookie, principal,
            new AuthenticationProperties { IsPersistent = rememberMe });
    }

    public Task SignOutAdminAsync(HttpContext httpContext)
    {
        return httpContext.SignOutAsync(AdminCookie);
    }

    // Deletes an admin. Their appointments, requests, announcements and stock history stay,
    // but no longer point to them. The last remaining admin can't be deleted.
    public async Task<(bool Ok, string Message)> DeleteAdminAsync(int adminId)
    {
        var admin = await _db.Admins.FindAsync(adminId);
        if (admin == null) return (false, "Admin account not found.");

        if (await _db.Admins.CountAsync() <= 1)
            return (false, "You're the only admin. Add another admin before deleting this account.");

        var name = $"{admin.FirstName} {admin.LastName}";

        // Remove the links to this admin (all of these are optional)
        foreach (var a in await _db.Appointments.Where(x => x.ApprovedBy == adminId).ToListAsync())
            a.ApprovedBy = null;

        foreach (var r in await _db.AssistanceRequests.Where(x => x.HandledBy == adminId).ToListAsync())
            r.HandledBy = null;

        foreach (var n in await _db.Announcements.Where(x => x.PostedBy == adminId).ToListAsync())
            n.PostedBy = null;

        foreach (var s in await _db.StockMovements.Where(x => x.AdminId == adminId).ToListAsync())
            s.AdminId = null;

        // Old password reset codes for this admin
        var resets = await _db.PasswordResets
            .Where(r => r.AccountId == adminId && r.AccountType == AdminType)
            .ToListAsync();
        _db.PasswordResets.RemoveRange(resets);

        _db.Admins.Remove(admin);

        try
        {
            await _db.SaveChangesAsync();   // one save = all or nothing
        }
        catch (DbUpdateException)
        {
            return (false, $"{name}'s account is still linked to other records and can't be deleted.");
        }

        return (true, $"{name}'s admin account was deleted.");
    }

    // =============== FORGOT PASSWORD ===============

    public async Task<bool> SendResetCodeAsync(string email, string accountType)
    {
        var key = email.Trim().ToLower();
        var accountId = await FindAccountIdAsync(key, accountType);
        if (accountId == null) return false;

        // Cancel older unused codes for this account
        var oldCodes = await _db.PasswordResets
            .Where(r => r.AccountId == accountId.Value && r.AccountType == accountType && !r.IsUsed)
            .ToListAsync();
        foreach (var old in oldCodes)
        {
            old.IsUsed = true;
        }

        var code = Random.Shared.Next(100000, 1000000).ToString();   // 6 digits

        _db.PasswordResets.Add(new PasswordReset
        {
            AccountId = accountId.Value,
            AccountType = accountType,
            Code = code,
            ExpiresAt = DateTime.Now.AddMinutes(15)
        });
        await _db.SaveChangesAsync();

        await _emailSms.SendResetCodeAsync(key, code);
        return true;
    }

    public async Task<bool> VerifyResetCodeAsync(string email, string accountType, string code)
    {
        var accountId = await FindAccountIdAsync(email.Trim().ToLower(), accountType);
        if (accountId == null) return false;

        var reset = await FindValidCodeAsync(accountId.Value, accountType, code);
        return reset != null;
    }

    public async Task<bool> ResetPasswordAsync(string email, string accountType, string code, string newPassword)
    {
        var key = email.Trim().ToLower();
        var accountId = await FindAccountIdAsync(key, accountType);
        if (accountId == null) return false;

        var reset = await FindValidCodeAsync(accountId.Value, accountType, code);
        if (reset == null) return false;

        if (accountType == AdminType)
        {
            var admin = await _db.Admins.FindAsync(accountId.Value);
            if (admin == null) return false;
            admin.PasswordHash = _adminHasher.HashPassword(admin, newPassword);
        }
        else
        {
            var user = await _db.Users.FindAsync(accountId.Value);
            if (user == null) return false;
            user.PasswordHash = _userHasher.HashPassword(user, newPassword);
        }

        reset.IsUsed = true;
        await _db.SaveChangesAsync();
        return true;
    }

    // =============== HELPERS ===============

    private async Task<int?> FindAccountIdAsync(string email, string accountType)
    {
        if (accountType == AdminType)
        {
            return await _db.Admins
                .Where(a => a.Email == email)
                .Select(a => (int?)a.AdminId)
                .FirstOrDefaultAsync();
        }

        return await _db.Users
            .Where(u => u.Email == email)
            .Select(u => (int?)u.UserId)
            .FirstOrDefaultAsync();
    }

    private async Task<PasswordReset?> FindValidCodeAsync(int accountId, string accountType, string code)
    {
        var now = DateTime.Now;

        return await _db.PasswordResets
            .Where(r => r.AccountId == accountId
                     && r.AccountType == accountType
                     && r.Code == code
                     && !r.IsUsed
                     && r.ExpiresAt > now)
            .OrderByDescending(r => r.ResetId)
            .FirstOrDefaultAsync();
    }
}