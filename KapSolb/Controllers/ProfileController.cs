using System.Security.Claims;
using KapSolb.Data;
using KapSolb.Services;
using KapSolb.Services.Interfaces;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = AuthenticationService.UserScheme)]
    public class ProfileController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IAuthenticationService _auth;

        public ProfileController(ApplicationDbContext db, IAuthenticationService auth)
        {
            _db = db;
            _auth = auth;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // GET /Profile
        public async Task<IActionResult> Index()
        {
            var user = await _db.Users.FindAsync(CurrentUserId);
            if (user == null) return await LogOutAndGoToLogin();

            var vm = new ProfileViewModel();
            vm.FullName = FullName(user.FirstName, user.MiddleName, user.LastName);
            vm.BarangayHealthId = user.BarangayHealthId;
            vm.Email = user.Email;
            vm.ContactNo = user.ContactNo;
            vm.Address = user.Address;
            vm.Birthdate = user.Birthdate;
            vm.Age = AgeFrom(user.Birthdate);
            vm.Sex = user.Sex;
            vm.BloodType = user.BloodType;
            vm.MedicalNotes = user.MedicalNotes;
            vm.EmergencyName = user.EmergencyName;
            vm.EmergencyRelationship = user.EmergencyRelationship;
            vm.EmergencyContactNo = user.EmergencyContactNo;
            vm.MemberSince = user.CreatedAt;

            return View(vm);
        }

        // GET /Profile/Edit
        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var user = await _db.Users.FindAsync(CurrentUserId);
            if (user == null) return await LogOutAndGoToLogin();

            var vm = new EditProfileViewModel();
            vm.FirstName = user.FirstName;
            vm.MiddleName = user.MiddleName;
            vm.LastName = user.LastName;
            vm.Address = user.Address;
            vm.Email = user.Email;
            vm.ContactNo = user.ContactNo;
            vm.Birthdate = user.Birthdate;
            vm.Sex = user.Sex;
            vm.BloodType = user.BloodType;
            vm.MedicalNotes = user.MedicalNotes;
            vm.EmergencyName = user.EmergencyName;
            vm.EmergencyRelationship = user.EmergencyRelationship;
            vm.EmergencyContactNo = user.EmergencyContactNo;
            vm.BarangayHealthId = user.BarangayHealthId;

            return View(vm);
        }

        // POST /Profile/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditProfileViewModel model)
        {
            int userId = CurrentUserId;
            var user = await _db.Users.FindAsync(userId);
            if (user == null) return await LogOutAndGoToLogin();

            // Health ID is never editable: always show the real one
            model.BarangayHealthId = user.BarangayHealthId;

            if (model.Birthdate != null && model.Birthdate.Value.Date > DateTime.Today)
            {
                ModelState.AddModelError(nameof(model.Birthdate), "Birthdate cannot be in the future.");
            }

            // Lowercase, same as registration, so login keeps working
            string email = (model.Email ?? "").Trim().ToLower();
            bool emailTaken = await _db.Users.AnyAsync(u => u.Email == email && u.UserId != userId);
            if (emailTaken)
            {
                ModelState.AddModelError(nameof(model.Email), "This email is already used by another account.");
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
            user.EmergencyRelationship = Clean(model.EmergencyRelationship);
            user.EmergencyContactNo = Clean(model.EmergencyContactNo);

            await _db.SaveChangesAsync();

            // Sign in again so the new name/email show in the layout right away
            await _auth.SignInUserAsync(HttpContext, user);

            TempData["Success"] = "Your profile has been updated.";
            return RedirectToAction(nameof(Index));
        }

        // POST /Profile/Delete   (the button is on the Settings page)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(DeleteAccountViewModel model)
        {
            int userId = CurrentUserId;
            var user = await _db.Users.FindAsync(userId);
            if (user == null) return await LogOutAndGoToLogin();

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter your password to confirm.";
                return RedirectToAction("Index", "Settings");
            }

            // Same check as login
            var check = await _auth.ValidateUserAsync(user.Email, model.Password);
            if (check == null || check.UserId != userId)
            {
                TempData["Error"] = "Incorrect password. Your account was not deleted.";
                return RedirectToAction("Index", "Settings");
            }

            // Delete everything that belongs to this resident, all or nothing
            using (var tx = await _db.Database.BeginTransactionAsync())
            {
                await _db.Appointments.Where(a => a.UserId == userId).ExecuteDeleteAsync();
                await _db.AssistanceRequests.Where(r => r.UserId == userId).ExecuteDeleteAsync();
                await _db.BmiRecords.Where(b => b.UserId == userId).ExecuteDeleteAsync();
                await _db.CalorieRecords.Where(c => c.UserId == userId).ExecuteDeleteAsync();
                await _db.TriviaScores.Where(t => t.UserId == userId).ExecuteDeleteAsync();
                await _db.Notifications.Where(n => n.UserId == userId).ExecuteDeleteAsync();

                _db.Users.Remove(user);
                await _db.SaveChangesAsync();

                await tx.CommitAsync();
            }

            await _auth.SignOutUserAsync(HttpContext);

            TempData["Success"] = "Your account has been deleted.";
            return RedirectToAction("Index", "Home");
        }

        // ---------- helpers ----------

        private async Task<IActionResult> LogOutAndGoToLogin()
        {
            await _auth.SignOutUserAsync(HttpContext);
            return RedirectToAction("Login", "Account");
        }

        private static string FullName(string first, string? middle, string last)
        {
            if (string.IsNullOrWhiteSpace(middle)) return first + " " + last;
            return first + " " + middle + " " + last;
        }

        private static int? AgeFrom(DateTime? birthdate)
        {
            if (birthdate == null) return null;
            DateTime today = DateTime.Today;
            int age = today.Year - birthdate.Value.Year;
            if (birthdate.Value.Date > today.AddYears(-age)) age--;
            return age;
        }

        private static string? Clean(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            return text.Trim();
        }
    }
}