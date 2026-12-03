using KapSolb.Models;
using KapSolb.Models.Enums;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Mvc;
using AuthService = KapSolb.Services.Interfaces.IAuthenticationService;

namespace KapSolb.Controllers
{
    public class AdminAccountController : Controller
    {
        private const string AdminType = "Admin";
        private readonly AuthService _auth;

        public AdminAccountController(AuthService auth)
        {
            _auth = auth;
        }

        // ---------- LOG IN ----------
        [HttpGet]
        public IActionResult Login()
        {
            return View(new AdminLoginViewModel());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(AdminLoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var admin = await _auth.ValidateAdminAsync(model.Username, model.Password);
            if (admin == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid credentials.");
                return View(model);
            }

            await _auth.SignInAdminAsync(HttpContext, admin, model.RememberMe);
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
                Email = model.Email.Trim(),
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

        // ---------- FORGOT PASSWORD ----------
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new AdminForgotPasswordViewModel());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(AdminForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            // Always show "Check Your Email" so nobody can find out which e-mails are registered
            await _auth.SendResetCodeAsync(model.Email, AdminType);
            return RedirectToAction(nameof(ResetLinkSent), new { email = model.Email.Trim() });
        }

        // ---------- CHECK YOUR EMAIL ----------
        [HttpGet]
        public IActionResult ResetLinkSent(string? email)
        {
            ViewData["Email"] = email;
            return View();
        }

        // ---------- LOG OUT (from the Logout Confirm pop-up) ----------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _auth.SignOutAdminAsync(HttpContext);
            return RedirectToAction(nameof(Login));
        }
    }
}