using System.Security.Claims;
using KapSolb.Data;
using KapSolb.Services;
using KapSolb.Services.Interfaces;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = AuthenticationService.UserScheme)]
    public class ProfileController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IAuthenticationService _auth;

        private const int MaxPhotoSize = 2 * 1024 * 1024;

        public ProfileController(
            ApplicationDbContext db,
            IAuthenticationService auth)
        {
            _db = db;
            _auth = auth;
        }

        private int CurrentUserId =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // GET /Profile

        public async Task<IActionResult> Index()
        {
            var user = await _db.Users.FindAsync(CurrentUserId);

            if (user == null)
                return await LogOutAndGoToLogin();

            var vm = new ProfileViewModel
            {
                FullName = FullName(
                    user.FirstName,
                    user.MiddleName,
                    user.LastName),

                BarangayHealthId = user.BarangayHealthId,
                Email = user.Email,
                ContactNo = user.ContactNo,
                Address = user.Address,
                Birthdate = user.Birthdate,
                Age = AgeFrom(user.Birthdate),
                Sex = user.Sex,
                BloodType = user.BloodType,
                MedicalNotes = user.MedicalNotes,
                EmergencyName = user.EmergencyName,
                EmergencyRelationship = user.EmergencyRelationship,
                EmergencyContactNo = user.EmergencyContactNo,
                MemberSince = user.CreatedAt
            };

            return View(vm);
        }

        // FE-33: Display the logged-in resident's profile picture

        [HttpGet]
        [ResponseCache(
            NoStore = true,
            Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Picture()
        {
            var photo = await _db.Users
                .AsNoTracking()
                .Where(u => u.UserId == CurrentUserId)
                .Select(u => new
                {
                    u.ProfilePicture,
                    u.ProfilePictureContentType
                })
                .FirstOrDefaultAsync();

            if (photo == null ||
                photo.ProfilePicture == null ||
                photo.ProfilePicture.Length == 0)
            {
                return Redirect(
                    Url.Content("~/images/mascot/mascot-avatar.png")
                );
            }

            var contentType = DetectImageType(
                photo.ProfilePicture
            );

            if (contentType == null)
            {
                return Redirect(
                    Url.Content("~/images/mascot/mascot-avatar.png")
                );
            }

            Response.Headers["X-Content-Type-Options"] =
                "nosniff";

            return File(
                photo.ProfilePicture,
                contentType
            );
        }

        // FE-33: Upload or replace profile picture

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(3 * 1024 * 1024)]
        [RequestFormLimits(
            MultipartBodyLengthLimit = 3 * 1024 * 1024)]
        public async Task<IActionResult> UploadPicture(
            IFormFile? photo)
        {
            var user = await _db.Users.FindAsync(CurrentUserId);

            if (user == null)
                return await LogOutAndGoToLogin();

            if (photo == null || photo.Length == 0)
            {
                TempData["Error"] =
                    "Please select a profile picture.";

                return RedirectToAction(nameof(Index));
            }

            if (photo.Length > MaxPhotoSize)
            {
                TempData["Error"] =
                    "Profile picture must not exceed 2 MB.";

                return RedirectToAction(nameof(Index));
            }

            var extension = Path
                .GetExtension(photo.FileName)
                .ToLowerInvariant();

            if (extension != ".jpg" &&
                extension != ".jpeg" &&
                extension != ".png")
            {
                TempData["Error"] =
                    "Please upload a JPG, JPEG or PNG image.";

                return RedirectToAction(nameof(Index));
            }

            using var stream = new MemoryStream();

            await photo.CopyToAsync(stream);

            if (stream.Length > MaxPhotoSize)
            {
                TempData["Error"] =
                    "Profile picture must not exceed 2 MB.";

                return RedirectToAction(nameof(Index));
            }

            byte[] bytes = stream.ToArray();

            string? contentType = DetectImageType(bytes);

            bool validType =
                (extension == ".png" &&
                 contentType == "image/png")
                ||
                ((extension == ".jpg" ||
                  extension == ".jpeg") &&
                 contentType == "image/jpeg");

            if (!validType)
            {
                TempData["Error"] =
                    "Invalid image file. Please select a valid JPG or PNG.";

                return RedirectToAction(nameof(Index));
            }

            user.ProfilePicture = bytes;
            user.ProfilePictureContentType = contentType;

            await _db.SaveChangesAsync();

            TempData["Success"] =
                "Your profile picture has been updated.";

            return RedirectToAction(nameof(Index));
        }

        // FE-33: Restore default profile picture

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemovePicture()
        {
            var user = await _db.Users.FindAsync(CurrentUserId);

            if (user == null)
                return await LogOutAndGoToLogin();

            user.ProfilePicture = null;
            user.ProfilePictureContentType = null;

            await _db.SaveChangesAsync();

            TempData["Success"] =
                "Your default profile picture has been restored.";

            return RedirectToAction(nameof(Index));
        }

        // Check actual file signatures instead of trusting
        // the browser-provided content type.

        private static string? DetectImageType(byte[] bytes)
        {
            // PNG signature

            if (bytes.Length >= 24 &&
                bytes[0] == 0x89 &&
                bytes[1] == 0x50 &&
                bytes[2] == 0x4E &&
                bytes[3] == 0x47 &&
                bytes[4] == 0x0D &&
                bytes[5] == 0x0A &&
                bytes[6] == 0x1A &&
                bytes[7] == 0x0A &&
                bytes[12] == 0x49 &&
                bytes[13] == 0x48 &&
                bytes[14] == 0x44 &&
                bytes[15] == 0x52)
            {
                return "image/png";
            }

            // JPEG signature (start bytes only; some phone photos
            // have extra data after the end marker)

            if (bytes.Length >= 3 &&
                bytes[0] == 0xFF &&
                bytes[1] == 0xD8 &&
                bytes[2] == 0xFF)
            {
                return "image/jpeg";
            }

            return null;
        }

        // GET /Profile/Edit

        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var user = await _db.Users.FindAsync(CurrentUserId);

            if (user == null)
                return await LogOutAndGoToLogin();

            var vm = new EditProfileViewModel
            {
                FirstName = user.FirstName,
                MiddleName = user.MiddleName,
                LastName = user.LastName,
                Address = user.Address,
                Email = user.Email,
                ContactNo = user.ContactNo,
                Birthdate = user.Birthdate,
                Sex = user.Sex,
                BloodType = user.BloodType,
                MedicalNotes = user.MedicalNotes,
                EmergencyName = user.EmergencyName,
                EmergencyRelationship = user.EmergencyRelationship,
                EmergencyContactNo = user.EmergencyContactNo,
                BarangayHealthId = user.BarangayHealthId
            };

            return View(vm);
        }

        // POST /Profile/Edit

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            EditProfileViewModel model)
        {
            int userId = CurrentUserId;

            var user = await _db.Users.FindAsync(userId);

            if (user == null)
                return await LogOutAndGoToLogin();

            model.BarangayHealthId = user.BarangayHealthId;

            ModelState.Remove(nameof(model.BarangayHealthId));

            if (model.Birthdate != null &&
                model.Birthdate.Value.Date > DateTime.Today)
            {
                ModelState.AddModelError(
                    nameof(model.Birthdate),
                    "Birthdate cannot be in the future."
                );
            }

            string email =
                (model.Email ?? "").Trim().ToLower();

            bool emailTaken = await _db.Users.AnyAsync(u =>
                u.Email == email &&
                u.UserId != userId);

            if (emailTaken)
            {
                ModelState.AddModelError(
                    nameof(model.Email),
                    "This email is already used by another account."
                );
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please check the form.";

                return View(model);
            }

            user.FirstName = model.FirstName.Trim();
            user.MiddleName = Clean(model.MiddleName);
            user.LastName = model.LastName.Trim();
            user.Address = model.Address.Trim();
            user.Email = email;
            user.ContactNo = model.ContactNo.Trim();
            user.Birthdate = model.Birthdate;
            user.Sex = Clean(model.Sex);
            user.BloodType = Clean(model.BloodType);
            user.MedicalNotes = Clean(model.MedicalNotes);
            user.EmergencyName = Clean(model.EmergencyName);

            user.EmergencyRelationship =
                Clean(model.EmergencyRelationship);

            user.EmergencyContactNo =
                Clean(model.EmergencyContactNo);

            await _db.SaveChangesAsync();

            await _auth.SignInUserAsync(HttpContext, user);

            TempData["Success"] =
                "Your profile has been updated.";

            return RedirectToAction(nameof(Index));
        }

        // POST /Profile/Delete

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(
            DeleteAccountViewModel model)
        {
            int userId = CurrentUserId;

            var user = await _db.Users.FindAsync(userId);

            if (user == null)
                return await LogOutAndGoToLogin();

            if (!ModelState.IsValid)
            {
                TempData["Error"] =
                    "Please enter your password to confirm.";

                return RedirectToAction("Index", "Settings");
            }

            var check = await _auth.ValidateUserAsync(
                user.Email,
                model.Password
            );

            if (check == null || check.UserId != userId)
            {
                TempData["Error"] =
                    "Incorrect password. Your account was not deleted.";

                return RedirectToAction("Index", "Settings");
            }

            using (var tx =
                await _db.Database.BeginTransactionAsync())
            {
                await _db.Appointments
                    .Where(a => a.UserId == userId)
                    .ExecuteDeleteAsync();

                await _db.AssistanceRequests
                    .Where(r => r.UserId == userId)
                    .ExecuteDeleteAsync();

                await _db.BmiRecords
                    .Where(b => b.UserId == userId)
                    .ExecuteDeleteAsync();

                await _db.CalorieRecords
                    .Where(c => c.UserId == userId)
                    .ExecuteDeleteAsync();

                await _db.TriviaScores
                    .Where(t => t.UserId == userId)
                    .ExecuteDeleteAsync();

                await _db.TriviaDailyAttempts
                    .Where(t => t.UserId == userId)
                    .ExecuteDeleteAsync();

                await _db.Notifications
                    .Where(n => n.UserId == userId)
                    .ExecuteDeleteAsync();

                // The profile picture is also deleted
                // because it is stored in the user record.

                _db.Users.Remove(user);

                await _db.SaveChangesAsync();

                await tx.CommitAsync();
            }

            await _auth.SignOutUserAsync(HttpContext);

            TempData["Success"] =
                "Your account has been deleted.";

            return RedirectToAction("Index", "Home");
        }

        // Helpers

        private async Task<IActionResult> LogOutAndGoToLogin()
        {
            await _auth.SignOutUserAsync(HttpContext);

            return RedirectToAction("Login", "Account");
        }

        private static string FullName(
            string first,
            string? middle,
            string last)
        {
            if (string.IsNullOrWhiteSpace(middle))
                return first + " " + last;

            return first + " " + middle + " " + last;
        }

        private static int? AgeFrom(DateTime? birthdate)
        {
            if (birthdate == null)
                return null;

            DateTime today = DateTime.Today;

            int age = today.Year - birthdate.Value.Year;

            if (birthdate.Value.Date > today.AddYears(-age))
                age--;

            return age;
        }

        private static string? Clean(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;

            return text.Trim();
        }
    }
}