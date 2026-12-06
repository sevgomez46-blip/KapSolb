using System.Security.Claims;
using KapSolb.Data;
using KapSolb.Models;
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
        private readonly ApplicationDbContext _context;

        public AdminAccountController(ApplicationDbContext context)
        {
            _context = context;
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
            // Accepts either an email or an ID number field from the form
            var login = new[] { "Email", "IdNumber", "IDNumber", "LoginId", "Username" }
                .Select(key => Request.Form[key].ToString().Trim())
                .FirstOrDefault(value => value != "") ?? "";
            var password = Request.Form["Password"].ToString();

            var admin = await _context.Admins
                .FirstOrDefaultAsync(a => a.Email == login || a.IdNumber.ToString() == login);

            if (admin == null || password == "" ||
                new PasswordHasher<Admin>().VerifyHashedPassword(admin, admin.PasswordHash, password)
                    == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(string.Empty, "Invalid login or password.");
                ViewData["ReturnUrl"] = returnUrl;
                return View("Login");
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, admin.AdminId.ToString()),
                new(ClaimTypes.Name, $"{admin.FirstName} {admin.LastName}"),
                new(ClaimTypes.Email, admin.Email),
                new(ClaimTypes.Role, "Admin"),
                new(ClaimTypes.Role, admin.Role.ToString())
            };

            await HttpContext.SignInAsync(Scheme,
                new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme)));

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction("Dashboard", "Admin");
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
    }
}