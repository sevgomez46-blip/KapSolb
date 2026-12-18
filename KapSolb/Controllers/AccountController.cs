using KapSolb.Models;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Mvc;
using AuthService = KapSolb.Services.Interfaces.IAuthenticationService;

namespace KapSolb.Controllers
{
    public class AccountController : Controller
    {
        private const string UserType = KapSolb.Services.AuthenticationService.UserType;
        private readonly AuthService _auth;

        public AccountController(AuthService auth)
        {
            _auth = auth;
        }

        // ---------- LOGIN CHOICES (Patient / Admin) ----------
        [HttpGet]
        public IActionResult Choose()
        {
            return View("LoginChoices");
        }

        // ---------- LOG IN ----------
        [HttpGet]
        public IActionResult Login()
        {
            return View(new LoginViewModel());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            // Residents log in with email only (BE-02)
            if (string.IsNullOrWhiteSpace(model.Username) || !model.Username.Contains('@'))
            {
                ModelState.AddModelError(nameof(model.Username), "Please log in with your email address.");
                return View(model);
            }

            var user = await _auth.ValidateUserAsync(model.Username, model.Password);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid credentials.");
                return View(model);
            }

            await _auth.SignInUserAsync(HttpContext, user);

            return RedirectToAction("Index", "Dashboard");
        }

        // ---------- SIGN UP ----------
        [HttpGet]
        public IActionResult Register()
        {
            return View(new RegisterViewModel());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = new User
            {
                FirstName = model.FirstName.Trim(),
                MiddleName = string.IsNullOrWhiteSpace(model.MiddleName) ? null : model.MiddleName.Trim(),
                LastName = model.LastName.Trim(),
                Address = model.Address.Trim(),
                BarangayHealthId = model.BarangayHealthId.Trim(),
                Email = model.Email,
                ContactNo = model.ContactNo.Trim()
            };

            var (success, error) = await _auth.RegisterUserAsync(user, model.Password);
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
            return View(new ForgotPasswordViewModel());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            // BE-03: same screen message for every email (privacy-safe).
            // Registered = code is emailed. Not registered = a note is emailed instead.
            await _auth.SendResetCodeAsync(model.Email, UserType);

            TempData["Success"] = $"We've sent instructions to {model.Email.Trim()}. " +
                                  "Check the spelling, and your Spam folder if you don't see it.";
            return RedirectToAction(nameof(ResetPassword), new { email = model.Email.Trim() });
        }

        // ---------- RESET PASSWORD ----------
        [HttpGet]
        public IActionResult ResetPassword(string? email)
        {
            if (string.IsNullOrWhiteSpace(email)) return RedirectToAction(nameof(ForgotPassword));
            return View(new ResetPasswordViewModel { Email = email });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var ok = await _auth.ResetPasswordAsync(model.Email, UserType, model.Code, model.NewPassword);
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
            await _auth.SignOutUserAsync(HttpContext);
            return RedirectToAction("Index", "Home");
        }
    }
}