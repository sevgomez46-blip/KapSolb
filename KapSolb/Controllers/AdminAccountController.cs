using System.Security.Claims;
using KapSolb.Data;
using KapSolb.Models;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Controllers
{
    public class AdminAccountController : Controller
    {
        private const string Scheme = KapSolb.Services.AuthenticationService.AdminCookie;
        private const string AdminType = KapSolb.Services.AuthenticationService.AdminType;

        private readonly ApplicationDbContext _context;
        private readonly KapSolb.Services.Interfaces.IAuthenticationService _authService;

        public AdminAccountController(
            ApplicationDbContext context,
            KapSolb.Services.Interfaces.IAuthenticationService authService)
        {
            _context = context;
            _authService = authService;
        }

        // ---------- LOGIN (GET) ----------
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // ---------- LOGIN (POST) ----------
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        [ActionName("Login")]
        public async Task<IActionResult> LoginPost(string? returnUrl = null)
        {
            // The form sends ID number, e-mail (in the "Username" box) and password
            var idNumber = Request.Form["IdNumber"].ToString().Trim();
            var email = Request.Form["Username"].ToString().Trim().ToLower();
            var password = Request.Form["Password"].ToString();

            // Keeps what the user typed if the page has to be shown again
            var form = new AdminLoginViewModel { IdNumber = idNumber, Username = email };
            ViewData["ReturnUrl"] = returnUrl;

            if (idNumber == "" || email == "" || password == "")
            {
                ModelState.AddModelError(string.Empty, "Enter your ID number, e-mail and password.");
                return View("Login", form);
            }

            // The ID number and the e-mail must belong to the same admin
            var admin = await _context.Admins
                .FirstOrDefaultAsync(a => a.IdNumber == idNumber && a.Email.ToLower() == email);

            if (admin == null ||
                new PasswordHasher<Admin>().VerifyHashedPassword(admin, admin.PasswordHash, password)
                    == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(string.Empty, "Invalid ID number, e-mail or password.");
                return View("Login", form);
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, admin.AdminId.ToString()),
                new(ClaimTypes.Name, $"{admin.FirstName} {admin.LastName}"),
                new(ClaimTypes.Email, admin.Email),
                new(ClaimTypes.Role, "Admin")
            };

            await HttpContext.SignInAsync(Scheme,
                new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme)));

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction("Dashboard", "Admin");
        }

        // ---------- ADD ADMIN ACCOUNT (GET) ----------
        // Only a logged-in admin can create admin accounts (no public sign up).
        [HttpGet]
        [Authorize(AuthenticationSchemes = Scheme)]
        public IActionResult Register(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = SafeReturnUrl(returnUrl) ?? "/ClinicSettings";
            return View(new AdminRegisterViewModel());
        }

        // ---------- ADD ADMIN ACCOUNT (POST) ----------
        [HttpPost]
        [Authorize(AuthenticationSchemes = Scheme)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(AdminRegisterViewModel model, string? returnUrl = null)
        {
            var back = SafeReturnUrl(returnUrl) ?? "/ClinicSettings";
            ViewData["ReturnUrl"] = back;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var admin = new Admin
            {
                IdNumber = model.IdNumber.Trim(),
                FirstName = model.FirstName.Trim(),
                MiddleName = string.IsNullOrWhiteSpace(model.MiddleName) ? null : model.MiddleName.Trim(),
                LastName = model.LastName.Trim(),
                Email = model.Email.Trim(),
                ContactNo = model.ContactNo.Trim()
            };

            // Checks for a duplicate email or ID number, hashes the password, and saves
            var (success, error) = await _authService.RegisterAdminAsync(admin, model.Password);
            if (!success)
            {
                ModelState.AddModelError(string.Empty, error);
                return View(model);
            }

            TempData["ModalTitle"] = "Admin account created!";
            TempData["ModalText"] = $"{admin.FirstName} {admin.LastName} can now log in.";
            return LocalRedirect(back);
        }

        // ---------- FORGOT PASSWORD (GET) ----------
        [HttpGet]
        [AllowAnonymous]
        public IActionResult ForgotPassword()
        {
            return View(new AdminForgotPasswordViewModel());
        }

        // ---------- FORGOT PASSWORD (POST) ----------
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(AdminForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var id = model.IdNumber.Trim();
            var email = model.Email.Trim().ToLower();

            // The ID number and the e-mail must belong to the same admin
            var admin = await _context.Admins
                .FirstOrDefaultAsync(a => a.IdNumber == id && a.Email.ToLower() == email);

            if (admin == null)
            {
                ModelState.AddModelError(string.Empty,
                    "We couldn't find an admin account with that ID number and e-mail.");
                return View(model);
            }

            // Saves a 6-digit code (valid for 15 minutes) and emails it to the saved address
            await _authService.SendResetCodeAsync(admin.Email, AdminType);

            TempData["Success"] = "A verification code was sent to your email.";
            return RedirectToAction(nameof(ResetPassword), new { email = admin.Email });
        }

        // ---------- RESET PASSWORD (GET) ----------
        [HttpGet]
        [AllowAnonymous]
        public IActionResult ResetPassword(string? email = null)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return RedirectToAction(nameof(ForgotPassword));
            }

            return View(new AdminResetPasswordViewModel { Email = email });
        }

        // ---------- RESET PASSWORD (POST) ----------
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(AdminResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Checks the code, saves the new hashed password, and marks the code as used
            var ok = await _authService.ResetPasswordAsync(
                model.Email.Trim(), AdminType, model.Code.Trim(), model.NewPassword);

            if (!ok)
            {
                ModelState.AddModelError(string.Empty,
                    "That code is wrong or has expired. Go back and ask for a new one.");
                return View(model);
            }

            TempData["Success"] = "Password updated! You can log in now.";
            return RedirectToAction(nameof(Login));
        }

        // ---------- LOGOUT (link or form) ----------
        [AcceptVerbs("GET", "POST")]
        [AllowAnonymous]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(Scheme);
            return Redirect("/");
        }

        // ---------- HELPERS ----------
        // Only allows going back to a page inside this site
        private string? SafeReturnUrl(string? url) =>
            !string.IsNullOrEmpty(url) && Url.IsLocalUrl(url) ? url : null;
    }
}