using System.Security.Claims;
using KapSolb.Data;
using KapSolb.Models;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AuthService = KapSolb.Services.Interfaces.IAuthenticationService;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = KapSolb.Services.AuthenticationService.AdminCookie)]
    public class AdminProfileController : Controller
    {
        private static readonly string[] PhotoExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxPhotoBytes = 2 * 1024 * 1024; // 2 MB

        private readonly ApplicationDbContext _db;
        private readonly AuthService _auth;
        private readonly IWebHostEnvironment _env;
        private readonly PasswordHasher<Admin> _hasher = new(); // same hasher as AuthenticationService

        public AdminProfileController(ApplicationDbContext db, AuthService auth, IWebHostEnvironment env)
        {
            _db = db;
            _auth = auth;
            _env = env;
        }

        private string PhotoFolder => Path.Combine(_env.WebRootPath, "uploads", "admins");

        // ---------- SHOW PROFILE ----------
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var admin = await GetCurrentAdminAsync();
            if (admin == null) return await SignOutToLogin();

            return View(BuildViewModel(admin));
        }

        // ---------- SAVE PERSONAL & CONTACT INFO ----------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateInfo([Bind(Prefix = "Info")] AdminProfileInfoInput info)
        {
            var admin = await GetCurrentAdminAsync();
            if (admin == null) return await SignOutToLogin();

            var email = (info.Email ?? "").Trim().ToLower();

            if (ModelState.IsValid &&
                await _db.Admins.AnyAsync(a => a.Email == email && a.AdminId != admin.AdminId))
            {
                ModelState.AddModelError("Info.Email", "This email is already used by another admin.");
            }

            if (!ModelState.IsValid)
            {
                var vm = BuildViewModel(admin);
                vm.Info = info;
                return View(nameof(Index), vm);
            }

            admin.FirstName = info.FirstName.Trim();
            admin.LastName = info.LastName.Trim();
            admin.Email = email;
            admin.ContactNo = info.ContactNo.Trim();
            await _db.SaveChangesAsync();

            // Refresh the login cookie so the new name/email show everywhere
            await _auth.SignInAdminAsync(HttpContext, admin);

            TempData["ProfileSuccess"] = "Your details were saved.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- CHANGE PASSWORD ----------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePassword([Bind(Prefix = "Security")] AdminPasswordInput input)
        {
            var admin = await GetCurrentAdminAsync();
            if (admin == null) return await SignOutToLogin();

            if (ModelState.IsValid &&
                _hasher.VerifyHashedPassword(admin, admin.PasswordHash, input.CurrentPassword)
                    == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError("Security.CurrentPassword", "Current password is incorrect.");
            }

            if (!ModelState.IsValid)
            {
                return View(nameof(Index), BuildViewModel(admin));
            }

            admin.PasswordHash = _hasher.HashPassword(admin, input.NewPassword);
            await _db.SaveChangesAsync();

            TempData["ProfileSuccess"] = "Password updated.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- UPLOAD PHOTO ----------
        [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(5 * 1024 * 1024)]
        public async Task<IActionResult> UploadPhoto(IFormFile? photo)
        {
            var admin = await GetCurrentAdminAsync();
            if (admin == null) return await SignOutToLogin();

            if (photo == null || photo.Length == 0)
                return PhotoError("Please choose an image.");

            if (photo.Length > MaxPhotoBytes)
                return PhotoError("The photo must be 2 MB or smaller.");

            var ext = Path.GetExtension(photo.FileName).ToLowerInvariant();
            if (!PhotoExtensions.Contains(ext) || !photo.ContentType.StartsWith("image/"))
                return PhotoError("Use a JPG, PNG or WEBP image.");

            Directory.CreateDirectory(PhotoFolder);

            // Remove the old photo (it may have a different extension)
            foreach (var oldExt in PhotoExtensions)
            {
                var oldPath = Path.Combine(PhotoFolder, admin.AdminId + oldExt);
                if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
            }

            var path = Path.Combine(PhotoFolder, admin.AdminId + ext);
            await using (var stream = new FileStream(path, FileMode.Create))
            {
                await photo.CopyToAsync(stream);
            }

            TempData["ProfileSuccess"] = "Photo updated.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- HELPERS ----------
        private async Task<Admin?> GetCurrentAdminAsync()
        {
            var idText = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idText, out var id)) return null;
            return await _db.Admins.FindAsync(id);
        }

        private async Task<IActionResult> SignOutToLogin()
        {
            await _auth.SignOutAdminAsync(HttpContext);
            return RedirectToAction("Login", "AdminAccount");
        }

        private IActionResult PhotoError(string message)
        {
            TempData["ProfileError"] = message;
            return RedirectToAction(nameof(Index));
        }

        private AdminProfileViewModel BuildViewModel(Admin admin)
        {
            var middle = string.IsNullOrWhiteSpace(admin.MiddleName)
                ? ""
                : " " + admin.MiddleName.Trim()[0] + ".";

            var initials = (admin.FirstName.Length > 0 ? admin.FirstName[0].ToString() : "")
                         + (admin.LastName.Length > 0 ? admin.LastName[0].ToString() : "");

            return new AdminProfileViewModel
            {
                FullName = $"{admin.FirstName}{middle} {admin.LastName}",
                Initials = initials.ToUpper(),
                IdNumber = admin.IdNumber,
                Role = "Admin",   // admin roles were removed; every admin has the same access
                PhotoUrl = FindPhotoUrl(admin.AdminId),
                Info = new AdminProfileInfoInput
                {
                    FirstName = admin.FirstName,
                    LastName = admin.LastName,
                    Email = admin.Email,
                    ContactNo = admin.ContactNo
                }
            };
        }

        private string? FindPhotoUrl(int adminId)
        {
            foreach (var ext in PhotoExtensions)
            {
                var path = Path.Combine(PhotoFolder, adminId + ext);
                if (System.IO.File.Exists(path))
                {
                    var version = System.IO.File.GetLastWriteTimeUtc(path).Ticks;
                    return $"/uploads/admins/{adminId}{ext}?v={version}";
                }
            }
            return null;
        }
    }
}