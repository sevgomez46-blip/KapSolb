using System.Security.Claims;
using KapSolb.Data;
using KapSolb.Models;
using KapSolb.Models.Enums;
using KapSolb.Services;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = AuthenticationService.UserScheme)]
    public class AppointmentsController : Controller
    {
        private readonly ApplicationDbContext _db;

        public AppointmentsController(ApplicationDbContext db)
        {
            _db = db;
        }

        private int CurrentUserId =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        private string CurrentName =>
            User.FindFirstValue(ClaimTypes.Name) ?? "";

        private string CurrentHealthId =>
            User.FindFirstValue("HealthId") ?? "";

        // GET /Appointments
        public async Task<IActionResult> Index()
        {
            var book = new BookAppointmentViewModel
            {
                PreferredDate = DateTime.Today
            };

            var request = new RequestAssistanceViewModel();
            request.PreferredClaimDate = DateTime.Today;

            var vm = await BuildIndexAsync(book, request);

            return View(vm);
        }

        // POST /Appointments/Book
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Book(
            [Bind(Prefix = "Book")] BookAppointmentViewModel model)
        {
            int userId = CurrentUserId;

            var user = await _db.Users.FindAsync(userId);
            if (user == null)
                return RedirectToAction("Login", "Account");

            var index = await BuildIndexAsync(model, null);

            if (model.PreferredDate.Date < DateTime.Today)
            {
                ModelState.AddModelError(
                    "Book.PreferredDate",
                    "Date cannot be in the past."
                );
            }

            if (!index.TimeSlotOptions.Contains(model.TimeSlot))
            {
                ModelState.AddModelError(
                    "Book.TimeSlot",
                    "Please choose a valid time slot."
                );
            }

            if (!index.Services.Any(s => s.ServiceId == model.ServiceId))
            {
                ModelState.AddModelError(
                    "Book.ServiceId",
                    "Please choose a valid service."
                );
            }

            DateTime day = model.PreferredDate.Date;
            DateTime nextDay = day.AddDays(1);

            // BE-14: for today, reject slots that have already ended (shared rule in ClinicSlots)
            if (day == DateTime.Today &&
                !string.IsNullOrEmpty(model.TimeSlot) &&
                !ClinicSlots.IsStillOpen(day, model.TimeSlot))
            {
                ModelState.AddModelError(
                    "Book.TimeSlot",
                    "That time slot has already passed today. Please choose a later slot or another day."
                );
            }

            // BE-13: For Self / For Other
            string bookingFor = model.BookingFor == "Other" ? "Other" : "Self";
            string patientName;
            string? relationship = null;

            if (bookingFor == "Other")
            {
                patientName = (model.PatientName ?? "").Trim();
                relationship = model.PatientRelationship;

                if (string.IsNullOrWhiteSpace(patientName))
                {
                    ModelState.AddModelError(
                        "Book.PatientName",
                        "Please enter the patient's full name."
                    );
                }
                else if (patientName.Length > 100)
                {
                    patientName = patientName.Substring(0, 100);
                }

                if (string.IsNullOrEmpty(relationship) ||
                    !index.RelationshipOptions.Contains(relationship))
                {
                    ModelState.AddModelError(
                        "Book.PatientRelationship",
                        "Please choose your relationship to the patient."
                    );
                }
            }
            else
            {
                // Self: the name always comes from the account, not the form
                patientName = (user.FirstName + " " + user.LastName).Trim();
            }

            // Only one active booking per service, date and time slot
            bool alreadyBooked = await _db.Appointments.AnyAsync(a =>
                a.UserId == userId &&
                a.ServiceId == model.ServiceId &&
                a.AppointmentDate >= day &&
                a.AppointmentDate < nextDay &&
                a.TimeSlot == model.TimeSlot &&
                (
                    a.Status == AppointmentStatus.Pending ||
                    a.Status == AppointmentStatus.Confirmed ||
                    a.Status == AppointmentStatus.Rescheduled
                ));

            if (alreadyBooked)
            {
                ModelState.AddModelError(
                    "Book.TimeSlot",
                    "You already booked this service for that slot."
                );
            }

            if (!ModelState.IsValid)
            {
                // Show the first real error on the Appointments page
                var firstError = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m));

                TempData["Error"] = firstError ?? "Please check the booking form.";
                return RedirectToAction(nameof(Index));
            }

            var appt = new Appointment();

            // The logged-in resident is always the owner
            appt.UserId = userId;

            // BE-12: Health ID always comes from the account, never from the form
            appt.PatientBarangayHealthId = user.BarangayHealthId;

            // BE-13
            appt.BookingFor = bookingFor;
            appt.PatientName = patientName;
            appt.PatientRelationship = relationship;

            appt.ContactNo = user.ContactNo;
            appt.ServiceId = model.ServiceId;
            appt.AppointmentDate = day;
            appt.TimeSlot = model.TimeSlot;
            appt.Status = AppointmentStatus.Pending;

            if (!string.IsNullOrWhiteSpace(model.Notes))
            {
                appt.Notes = model.Notes.Trim();
            }

            // Unique temporary code
            appt.Code = Guid.NewGuid().ToString("N").Substring(0, 20);

            _db.Appointments.Add(appt);
            await _db.SaveChangesAsync();

            appt.Code = $"APT-{DateTime.Now.Year}-{appt.AppointmentId:D3}";

            await NotificationHelper.AddAsync(
                _db,
                userId,
                NotificationType.Appointment,
                "Appointment booked",
                $"Your appointment {appt.Code} on {day:MMM d, yyyy} ({appt.TimeSlot}) is pending confirmation.",
                appt.AppointmentId
            );

            await _db.SaveChangesAsync();

            TempData["Success"] = $"Appointment booked! Reference: {appt.Code}";

            return RedirectToAction(nameof(Mine));
        }

        // GET /Appointments/Mine
        public async Task<IActionResult> Mine()
        {
            int userId = CurrentUserId;

            // BE-18: hidden (deleted) appointments are not shown to the resident
            var appointments = await _db.Appointments
                .Include(a => a.Service)
                .Where(a => a.UserId == userId && !a.HiddenByResident)
                .ToListAsync();

            var requests = await _db.AssistanceRequests
                .Include(r => r.Service)
                .Where(r => r.UserId == userId)
                .ToListAsync();

            var items = new List<MyAppointmentItemViewModel>();

            foreach (var a in appointments)
            {
                var item = new MyAppointmentItemViewModel();

                item.Id = a.AppointmentId;
                item.IsRequest = false;
                item.Code = a.Code;
                item.Title = ServiceTitle(a.Service);
                item.Date = a.AppointmentDate;
                item.TimeOrPlace = a.TimeSlot;
                item.Summary = a.Notes;
                item.Status = a.Status.ToString();
                item.CanCancel = CanCancel(a.Status);
                item.CanDelete = CanDelete(a.Status);
                item.CanAccept = a.Status == AppointmentStatus.Rescheduled;

                items.Add(item);
            }

            foreach (var r in requests)
            {
                var item = new MyAppointmentItemViewModel();

                item.Id = r.RequestId;
                item.IsRequest = true;
                item.Code = r.Code;
                item.Title = ServiceTitle(r.Service);
                item.Date = r.ClaimDate;

                // BE-15: show the pickup time next to the claim method
                item.TimeOrPlace = string.IsNullOrEmpty(r.PickupTime)
                    ? r.ClaimMethod
                    : r.ClaimMethod + " · " + r.PickupTime;

                item.Summary = r.Details;
                item.Status = RequestStatusText(r.Status);
                item.CanCancel = r.Status == RequestStatus.Pending;
                item.CanDelete = false;

                items.Add(item);
            }

            var sorted = items
                .OrderByDescending(i => i.Date)
                .ToList();

            return View(sorted);
        }

        // GET /Appointments/Details/5
        public async Task<IActionResult> Details(int id)
        {
            int userId = CurrentUserId;

            var a = await _db.Appointments
                .Include(x => x.Service)
                .FirstOrDefaultAsync(
                    x => x.AppointmentId == id &&
                         x.UserId == userId
                );

            if (a == null)
                return NotFound();

            bool forOther = a.BookingFor == "Other";   // old rows (empty) = Self

            var vm = new AppointmentDetailsViewModel();

            vm.Code = a.Code;
            vm.ServiceCategory = a.Service?.Category ?? "";
            vm.SpecificService = a.Service?.ServiceName ?? "";

            vm.Name = string.IsNullOrWhiteSpace(a.PatientName)
                ? CurrentName
                : a.PatientName;

            // Older appointments without a saved ID use the account's ID
            vm.BarangayHealthId =
                string.IsNullOrWhiteSpace(a.PatientBarangayHealthId)
                    ? CurrentHealthId
                    : a.PatientBarangayHealthId;

            vm.Date = a.AppointmentDate;
            vm.TimeSlot = a.TimeSlot;
            vm.Details = a.Notes;
            vm.Status = a.Status.ToString();

            // BE-13
            vm.BookingFor = forOther ? "Other" : "Self";
            vm.PatientRelationship = forOther ? a.PatientRelationship : null;

            // Lucernas #1: the clinic's reason when it rescheduled or cancelled
            if (a.Status == AppointmentStatus.Rescheduled || a.Status == AppointmentStatus.Cancelled)
            {
                vm.StatusReason = a.StatusReason;
            }

            return PartialView("_AppointmentDetails", vm);
        }

        // POST /Appointments/Cancel/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            int userId = CurrentUserId;

            var a = await _db.Appointments
                .FirstOrDefaultAsync(
                    x => x.AppointmentId == id &&
                         x.UserId == userId
                );

            if (a == null)
                return NotFound();

            if (!CanCancel(a.Status))
            {
                TempData["Error"] = "This appointment can no longer be cancelled.";
                return RedirectToAction(nameof(Mine));
            }

            a.Status = AppointmentStatus.Cancelled;

            await NotificationHelper.AddAsync(
                _db,
                userId,
                NotificationType.Appointment,
                "Appointment cancelled",
                $"You cancelled appointment {a.Code}.",
                a.AppointmentId
            );

            await _db.SaveChangesAsync();

            TempData["Success"] = $"Appointment {a.Code} has been cancelled.";

            return RedirectToAction(nameof(Mine));
        }

        // POST /Appointments/AcceptReschedule/5
        // Lucernas #2: the resident accepts the clinic's new schedule
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AcceptReschedule(int id)
        {
            int userId = CurrentUserId;

            var a = await _db.Appointments
                .FirstOrDefaultAsync(
                    x => x.AppointmentId == id &&
                         x.UserId == userId &&
                         !x.HiddenByResident
                );

            if (a == null)
                return NotFound();

            if (a.Status != AppointmentStatus.Rescheduled)
            {
                TempData["Error"] = "Only rescheduled appointments can be accepted.";
                return RedirectToAction(nameof(Mine));
            }

            // The new schedule must not have passed already
            if (!ClinicSlots.IsStillOpen(a.AppointmentDate, a.TimeSlot))
            {
                TempData["Error"] = "The new schedule has already passed. Please cancel and book again.";
                return RedirectToAction(nameof(Mine));
            }

            a.Status = AppointmentStatus.Confirmed;

            await NotificationHelper.AddAsync(
                _db,
                userId,
                NotificationType.Appointment,
                "Reschedule accepted",
                $"You accepted the new schedule for {a.Code}: {a.AppointmentDate:MMM d, yyyy} ({a.TimeSlot}).",
                a.AppointmentId
            );

            await _db.SaveChangesAsync();

            TempData["Success"] = $"Appointment {a.Code} is confirmed for {a.AppointmentDate:MMM d, yyyy}.";

            return RedirectToAction(nameof(Mine));
        }

        // POST /Appointments/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            int userId = CurrentUserId;

            var a = await _db.Appointments
                .FirstOrDefaultAsync(
                    x => x.AppointmentId == id &&
                         x.UserId == userId &&
                         !x.HiddenByResident
                );

            if (a == null)
                return NotFound();

            if (!CanDelete(a.Status))
            {
                TempData["Error"] = "Only completed or cancelled appointments can be deleted.";
                return RedirectToAction(nameof(Mine));
            }

            // BE-18: hide from the resident only; the clinic keeps the record
            a.HiddenByResident = true;

            await _db.SaveChangesAsync();

            TempData["Success"] = $"Appointment {a.Code} was removed from your history.";

            return RedirectToAction(nameof(Mine));
        }

        // GET /Appointments/Directory
        public IActionResult Directory()
        {
            // TODO: read from the Doctors table
            var vm = new DirectoryViewModel();

            vm.Doctors.Add(("Dr. Maria Santos", "General Medicine", "Mon, Wed, Fri"));
            vm.Doctors.Add(("Dr. Jose Reyes", "Pediatrics", "Tue, Thu"));
            vm.Hotlines.Add(("Emergency", "911"));
            vm.BhwAssignments.Add(("Purok 1", "Ana Dela Cruz"));

            return PartialView("_Directory", vm);
        }

        // ---------- Helpers ----------

        private async Task<AppointmentsIndexViewModel> BuildIndexAsync(
            BookAppointmentViewModel? book,
            RequestAssistanceViewModel? request)
        {
            book ??= new BookAppointmentViewModel
            {
                PreferredDate = DateTime.Today
            };

            // BE-12/13: show the account's name and Health ID (read-only on the form)
            if (string.IsNullOrWhiteSpace(book.PatientName))
                book.PatientName = CurrentName;
            book.BarangayHealthId = CurrentHealthId;

            request ??= new RequestAssistanceViewModel();
            request.ResidentName = CurrentName;
            request.BarangayHealthId = CurrentHealthId;

            var allServices = await _db.Services
                .OrderBy(s => s.Category)
                .ThenBy(s => s.ServiceId)
                .Select(s => new ServiceOptionViewModel
                {
                    ServiceId = s.ServiceId,
                    Category = s.Category,
                    ServiceName = s.ServiceName
                })
                .ToListAsync();

            var vm = new AppointmentsIndexViewModel();

            vm.Book = book;
            vm.Request = request;
            vm.ResidentName = CurrentName;
            vm.BarangayHealthId = CurrentHealthId;

            vm.Services = allServices
                .Where(s => s.Category != ServiceSeeder.AssistanceCategory)
                .ToList();

            vm.AssistanceServices = allServices
                .Where(s => s.Category == ServiceSeeder.AssistanceCategory)
                .ToList();

            return vm;
        }

        private static string ServiceTitle(Service? service)
        {
            if (service == null)
                return "";

            return service.Category + ": " + service.ServiceName;
        }

        private static bool CanCancel(AppointmentStatus status)
        {
            return status == AppointmentStatus.Pending
                || status == AppointmentStatus.Confirmed
                || status == AppointmentStatus.Rescheduled;
        }

        private static bool CanDelete(AppointmentStatus status)
        {
            return status == AppointmentStatus.Completed
                || status == AppointmentStatus.Cancelled;
        }

        private static string RequestStatusText(RequestStatus status)
        {
            if (status == RequestStatus.ReadyForPickup)
                return "Ready for Pickup";

            if (status == RequestStatus.NotClaimed)
                return "Not Claimed";

            return status.ToString();
        }
    }
}