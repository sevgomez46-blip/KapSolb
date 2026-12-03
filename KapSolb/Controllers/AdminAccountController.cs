using KapSolb.Data;
using KapSolb.Models;
using KapSolb.Models.Enums;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AuthService = KapSolb.Services.Interfaces.IAuthenticationService;

namespace KapSolb.Controllers
{
    public class AdminAccountController : Controller
    {
        private const string AdminType = KapSolb.Services.AuthenticationService.AdminType;
        private readonly AuthService _auth;
        private readonly ApplicationDbContext _db;

        public AdminAccountController(AuthService auth, ApplicationDbContext db)
        {
            _auth = auth;
            _db = db;
        }

        // ---------- LOG IN (ID Number + E-mail or Number + Password) ----------
        [HttpGet]
        public IActionResult Login()
        {
            return View(new AdminLoginViewModel());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(AdminLoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var admin = await _auth.ValidateAdminAsync(model.IdNumber, model.Password);
            var key = model.Username.Trim();

            // The e-mail or contact number must belong to the same admin as the ID number
            if (admin == null ||
                (!admin.Email.Equals(key, StringComparison.OrdinalIgnoreCase) && admin.ContactNo != key))
            {
                ModelState.AddModelError(string.Empty, "Invalid credentials.");
                return View(model);
            }

            await _auth.SignInAdminAsync(HttpContext, admin);
            return RedirectToAction("Dashboard", "Admin");
        }

        // ---------- SIGN UP ----------
        [HttpGet]
        public IActionResult Register()
        {
            return View(new AdminRegisterViewModel());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(AdminRegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var admin = new Admin
            {
                FirstName = model.FirstName.Trim(),
                MiddleName = string.IsNullOrWhiteSpace(model.MiddleName) ? null : model.MiddleName.Trim(),
                LastName = model.LastName.Trim(),
                IdNumber = model.IdNumber.Trim(),
                Email = model.Email,
                ContactNo = model.ContactNo.Trim(),
                Role = AdminRole.Staff
            };

            var (success, error) = await _auth.RegisterAdminAsync(admin, model.Password);
            if (!success)
            {
                ModelState.AddModelError(string.Empty, error);
                return View(model);
            }

            TempData["Success"] = "Account created. You can now log in.";
            return RedirectToAction(nameof(Login));
        }

        // ---------- FORGOT PASSWORD (ID Number + Contact Number) ----------
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new AdminForgotPasswordViewModel());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(AdminForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var id = model.IdNumber.Trim();
            var contact = model.ContactNo.Trim();

            var email = await _db.Admins
                .Where(a => a.IdNumber == id && a.ContactNo == contact)
                .Select(a => a.Email)
                .FirstOrDefaultAsync();

            // The code is sent to the admin's e-mail (verification is e-mail only)
            if (email != null)
                await _auth.SendResetCodeAsync(email, AdminType);

            // Same message either way (safer)
            TempData["ResetEmail"] = email ?? "";
            TempData["Success"] = "If those details match an admin account, we sent a 6-digit code to its e-mail.";
            return RedirectToAction(nameof(ResetPassword));
        }

        // ---------- RESET PASSWORD ----------
        [HttpGet]
        public IActionResult ResetPassword()
        {
            var email = TempData["ResetEmail"] as string;
            if (email == null) return RedirectToAction(nameof(ForgotPassword));

            return View(new AdminResetPasswordViewModel { Email = email });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(AdminResetPasswordViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Email))
            {
                ModelState.Remove(nameof(model.Email));
                ModelState.AddModelError(string.Empty, "The code is wrong or has expired.");
                return View(model);
            }

            if (!ModelState.IsValid) return View(model);

            var ok = await _auth.ResetPasswordAsync(model.Email, AdminType, model.Code, model.NewPassword);
            if (!ok)
            {
                ModelState.AddModelError(string.Empty, "The code is wrong or has expired.");
                return View(model);
            }

            TempData["Success"] = "Password updated. You can now log in.";
            return RedirectToAction(nameof(Login));
        }

        // ---------- LOG OUT ----------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _auth.SignOutAdminAsync(HttpContext);
            return RedirectToAction(nameof(Login));
        }
    }
}