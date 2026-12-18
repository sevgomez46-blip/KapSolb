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

        private static DateTime PhilippineNow =>
            DateTime.UtcNow.AddHours(8);

        private static DateTime Today =>
            PhilippineNow.Date;

        // GET /Appointments

        public async Task<IActionResult> Index()
        {
            var book = new BookAppointmentViewModel
            {
                PreferredDate = Today,
                PatientType = "Self",
                PatientName = CurrentName,
                BarangayHealthId = CurrentHealthId
            };

            var request = new RequestAssistanceViewModel
            {
                PreferredClaimDate = Today
            };

            return View(await BuildIndexAsync(book, request));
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

            // Always use the real account owner's Health ID.

            model.BarangayHealthId = user.BarangayHealthId;

            ModelState.Remove("Book.BarangayHealthId");

            if (string.IsNullOrWhiteSpace(model.BarangayHealthId))
            {
                ModelState.AddModelError(
                    "Book.BarangayHealthId",
                    "Your account does not have a Barangay Health ID."
                );
            }

            // Booking for yourself.

            if (model.PatientType == "Self")
            {
                model.PatientName =
                    $"{user.FirstName} {user.LastName}".Trim();

                model.Relationship = null;

                ModelState.Remove("Book.PatientName");
                ModelState.Remove("Book.Relationship");
            }

            // Booking for another person.

            else if (model.PatientType == "Other")
            {
                model.PatientName = model.PatientName?.Trim();
                model.Relationship = model.Relationship?.Trim();

                if (string.IsNullOrWhiteSpace(model.Relationship))
                {
                    ModelState.AddModelError(
                        "Book.Relationship",
                        "Please enter your relationship to the patient."
                    );
                }
                else if (model.Relationship.Length > 50)
                {
                    ModelState.AddModelError(
                        "Book.Relationship",
                        "Relationship must not exceed 50 characters."
                    );
                }
            }
            else
            {
                ModelState.AddModelError(
                    "Book.PatientType",
                    "Please select Self or Other."
                );
            }

            if (string.IsNullOrWhiteSpace(model.PatientName))
            {
                ModelState.AddModelError(
                    "Book.PatientName",
                    "Please enter the patient's name."
                );
            }
            else if (model.PatientName.Length > 100)
            {
                ModelState.AddModelError(
                    "Book.PatientName",
                    "Patient name must not exceed 100 characters."
                );
            }

            var index = await BuildIndexAsync(model, null);

            DateTime now = PhilippineNow;
            DateTime day = model.PreferredDate.Date;

            bool validDate =
                day >= now.Date &&
                day < DateTime.MaxValue.Date;

            if (!validDate)
            {
                ModelState.AddModelError(
                    "Book.PreferredDate",
                    "Please choose a valid appointment date."
                );
            }

            bool validSlot =
                index.TimeSlotOptions.Contains(model.TimeSlot);

            if (!validSlot)
            {
                ModelState.AddModelError(
                    "Book.TimeSlot",
                    "Please choose a valid time slot."
                );
            }

            if (!index.Services.Any(
                s => s.ServiceId == model.ServiceId))
            {
                ModelState.AddModelError(
                    "Book.ServiceId",
                    "Please choose a valid service."
                );
            }

            // Reject past appointment slots.

            // BE-14: same end times as the admin side (ClinicSlots), using Philippine time.
            if (validSlot &&
                day == now.Date &&
                now.TimeOfDay >= ClinicSlots.EndOf(model.TimeSlot))
            {
                ModelState.AddModelError(
                    "Book.TimeSlot",
                    "That time slot has already passed today. " +
                    "Please choose another available slot."
                );
            }

            // Prevent duplicate active bookings.

            if (validDate && validSlot)
            {
                DateTime nextDay = day.AddDays(1);

                bool alreadyBooked =
                    await _db.Appointments.AnyAsync(a =>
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
            }

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .Where(e => !string.IsNullOrWhiteSpace(e))
                    .Distinct()
                    .ToList();

                TempData["Error"] = errors.Count > 0
                    ? string.Join(" ", errors)
                    : "Please check the booking form.";

                ViewData["ReopenBookModal"] = true;

                return View("Index", index);
            }

            string? relationship =
                model.PatientType == "Other"
                    ? model.Relationship?.Trim()
                    : null;

            // Preserve compatibility with both frontend
            // and backend booking fields.

            var appt = new Appointment
            {
                UserId = userId,

                PatientType = model.PatientType,
                BookingFor = model.PatientType,

                PatientName = model.PatientName!.Trim(),

                PatientBarangayHealthId =
                    user.BarangayHealthId,

                Relationship = relationship,
                PatientRelationship = relationship,

                HiddenByResident = false,

                ContactNo = user.ContactNo,
                ServiceId = model.ServiceId,
                AppointmentDate = day,
                TimeSlot = model.TimeSlot,
                Status = AppointmentStatus.Pending,

                Notes = string.IsNullOrWhiteSpace(model.Notes)
                    ? null
                    : model.Notes.Trim(),

                Code = Guid.NewGuid()
                    .ToString("N")
                    .Substring(0, 20)
            };

            using var transaction =
                await _db.Database.BeginTransactionAsync();

            _db.Appointments.Add(appt);

            await _db.SaveChangesAsync();

            appt.Code =
                $"APT-{PhilippineNow.Year}-{appt.AppointmentId:D3}";

            await NotificationHelper.AddAsync(
                _db,
                userId,
                NotificationType.Appointment,
                "Appointment booked",
                $"Your appointment {appt.Code} on " +
                $"{day:MMM d, yyyy} ({appt.TimeSlot}) " +
                "is pending confirmation.",
                appt.AppointmentId
            );

            await _db.SaveChangesAsync();

            await transaction.CommitAsync();

            TempData["Success"] =
                $"Appointment booked! Reference: {appt.Code}";

            return RedirectToAction(nameof(Mine));
        }

        // GET /Appointments/Mine

        public async Task<IActionResult> Mine()
        {
            int userId = CurrentUserId;

            // BE-18: Hidden appointments remain in clinic records.

            var appointments = await _db.Appointments
                .Include(a => a.Service)
                .Where(a =>
                    a.UserId == userId &&
                    !a.HiddenByResident)
                .ToListAsync();

            var requests = await _db.AssistanceRequests
                .Include(r => r.Service)
                .Where(r => r.UserId == userId)
                .ToListAsync();

            var items = new List<MyAppointmentItemViewModel>();

            foreach (var a in appointments)
            {
                items.Add(new MyAppointmentItemViewModel
                {
                    Id = a.AppointmentId,
                    IsRequest = false,
                    Code = a.Code,
                    Title = ServiceTitle(a.Service),
                    Date = a.AppointmentDate,
                    TimeOrPlace = a.TimeSlot,
                    Summary = a.Notes,
                    Status = a.Status.ToString(),
                    CanCancel = CanCancel(a.Status),
                    CanDelete = CanDelete(a.Status),

                    // Lucernas #2: Rescheduled -> resident can Accept
                    CanAccept = a.Status == AppointmentStatus.Rescheduled
                });
            }

            foreach (var r in requests)
            {
                string? pickupTime =
                    string.IsNullOrWhiteSpace(r.PickupTimeSlot)
                        ? r.PickupTime
                        : r.PickupTimeSlot;

                items.Add(new MyAppointmentItemViewModel
                {
                    Id = r.RequestId,
                    IsRequest = true,
                    Code = r.Code,
                    Title = ServiceTitle(r.Service),
                    Date = r.ClaimDate,

                    TimeOrPlace =
                        string.IsNullOrWhiteSpace(pickupTime)
                            ? r.ClaimMethod
                            : r.ClaimMethod + " · " + pickupTime,

                    Summary = r.Details,
                    Status = RequestStatusText(r.Status),
                    CanCancel = r.Status == RequestStatus.Pending,
                    CanDelete = false
                });
            }

            return View(items
                .OrderByDescending(i => i.Date)
                .ToList());
        }

        // GET /Appointments/Details/5

        public async Task<IActionResult> Details(int id)
        {
            int userId = CurrentUserId;

            var a = await _db.Appointments
                .Include(x => x.Service)
                .FirstOrDefaultAsync(x =>
                    x.AppointmentId == id &&
                    x.UserId == userId &&
                    !x.HiddenByResident);

            if (a == null)
                return NotFound();

            string patientType =
                string.IsNullOrWhiteSpace(a.PatientType)
                    ? (a.BookingFor == "Other" ? "Other" : "Self")
                    : a.PatientType;

            string? relationship =
                patientType == "Other"
                    ? (
                        string.IsNullOrWhiteSpace(a.Relationship)
                            ? a.PatientRelationship
                            : a.Relationship
                      )
                    : null;

            var vm = new AppointmentDetailsViewModel
            {
                Code = a.Code,
                ServiceCategory = a.Service?.Category ?? "",
                SpecificService = a.Service?.ServiceName ?? "",

                Name = string.IsNullOrWhiteSpace(a.PatientName)
                    ? CurrentName
                    : a.PatientName,

                BarangayHealthId =
                    string.IsNullOrWhiteSpace(a.PatientBarangayHealthId)
                        ? CurrentHealthId
                        : a.PatientBarangayHealthId,

                Date = a.AppointmentDate,
                TimeSlot = a.TimeSlot,
                Details = a.Notes,
                Status = a.Status.ToString(),

                BookingFor = patientType,
                PatientRelationship = relationship
            };

            ViewData["PatientType"] = patientType;
            ViewData["Relationship"] = relationship;
            ViewData["StatusReason"] = a.StatusReason;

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
                .FirstOrDefaultAsync(x =>
                    x.AppointmentId == id &&
                    x.UserId == userId &&
                    !x.HiddenByResident);

            if (a == null)
                return NotFound();

            if (!CanCancel(a.Status))
            {
                TempData["Error"] =
                    "This appointment can no longer be cancelled.";

                return RedirectToAction(nameof(Mine));
            }

            a.Status = AppointmentStatus.Cancelled;
            a.StatusReason = "Cancelled by the resident.";

            await NotificationHelper.AddAsync(
                _db,
                userId,
                NotificationType.Appointment,
                "Appointment cancelled",
                $"You cancelled appointment {a.Code}.",
                a.AppointmentId
            );

            await _db.SaveChangesAsync();

            TempData["Success"] =
                $"Appointment {a.Code} has been cancelled.";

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
                .FirstOrDefaultAsync(x =>
                    x.AppointmentId == id &&
                    x.UserId == userId &&
                    !x.HiddenByResident);

            if (a == null)
                return NotFound();

            if (!CanDelete(a.Status))
            {
                TempData["Error"] =
                    "Only completed or cancelled appointments can be deleted.";

                return RedirectToAction(nameof(Mine));
            }

            // Hide only from resident history.
            // Never delete the clinic's appointment record.

            a.HiddenByResident = true;

            await _db.SaveChangesAsync();

            TempData["Success"] =
                $"Appointment {a.Code} was removed from your history.";

            return RedirectToAction(nameof(Mine));
        }

        // GET /Appointments/Directory
        // BE-23: real doctors and clinic numbers instead of sample data
        public async Task<IActionResult> Directory()
        {
            var vm = new DirectoryViewModel();

            DateTime today = Today;

            var doctors = await _db.Doctors
                .AsNoTracking()
                .Include(d => d.Department)
                .Where(d => d.IsAvailable)
                .Where(d =>
                    d.OnLeaveUntil == null ||
                    d.OnLeaveUntil < today)
                .OrderBy(d => d.FullName)
                .ToListAsync();

            foreach (var d in doctors)
            {
                string specialty = d.Department == null
                    ? (d.Position ?? "")
                    : d.Department.Name;

                vm.Doctors.Add((d.FullName, specialty, d.DutyDays ?? ""));
            }

            var clinic = await _db.ClinicSettings
                .AsNoTracking()
                .FirstOrDefaultAsync();

            if (!string.IsNullOrWhiteSpace(clinic?.EmergencyNumber))
                vm.Hotlines.Add(("Emergency", clinic.EmergencyNumber));

            if (!string.IsNullOrWhiteSpace(clinic?.ContactNumber))
                vm.Hotlines.Add(("Health Center", clinic.ContactNumber));

            if (vm.Hotlines.Count == 0)
                vm.Hotlines.Add(("Emergency", "911"));

            // TODO: no BHW table yet; keep the sample until one exists
            vm.BhwAssignments.Add(("Purok 1", "Ana Dela Cruz"));

            return PartialView("_Directory", vm);
        }

        // Helpers

        private async Task<AppointmentsIndexViewModel> BuildIndexAsync(
            BookAppointmentViewModel? book,
            RequestAssistanceViewModel? request)
        {
            var user = await _db.Users.FindAsync(CurrentUserId);

            string ownerName = user == null
                ? CurrentName
                : $"{user.FirstName} {user.LastName}".Trim();

            string ownerHealthId =
                user?.BarangayHealthId ?? CurrentHealthId;

            book ??= new BookAppointmentViewModel
            {
                PreferredDate = Today,
                PatientType = "Self",
                PatientName = ownerName
            };

            book.BarangayHealthId = ownerHealthId;

            if (book.PatientType == "Self")
            {
                book.PatientName = ownerName;
                book.Relationship = null;
            }

            request ??= new RequestAssistanceViewModel
            {
                PreferredClaimDate = Today
            };

            request.ResidentName = ownerName;
            request.BarangayHealthId = ownerHealthId;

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

            return new AppointmentsIndexViewModel
            {
                Book = book,
                Request = request,

                ResidentName = ownerName,
                BarangayHealthId = ownerHealthId,

                Services = allServices
                    .Where(s =>
                        s.Category != ServiceSeeder.AssistanceCategory)
                    .ToList(),

                AssistanceServices = allServices
                    .Where(s =>
                        s.Category == ServiceSeeder.AssistanceCategory)
                    .ToList()
            };
        }

        private static string ServiceTitle(Service? service)
        {
            if (service == null)
                return "";

            return service.Category + ": " + service.ServiceName;
        }

        private static bool CanCancel(AppointmentStatus status)
        {
            return status == AppointmentStatus.Pending ||
                   status == AppointmentStatus.Confirmed ||
                   status == AppointmentStatus.Rescheduled;
        }

        private static bool CanDelete(AppointmentStatus status)
        {
            return status == AppointmentStatus.Completed ||
                   status == AppointmentStatus.Cancelled;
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