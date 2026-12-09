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
    public class RequestsController : Controller
    {
        private readonly ApplicationDbContext _db;

        public RequestsController(ApplicationDbContext db)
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

        // POST /Requests/Create

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind(Prefix = "Request")] RequestAssistanceViewModel model)
        {
            int userId = CurrentUserId;

            var user = await _db.Users.FindAsync(userId);

            if (user == null)
                return RedirectToAction("Login", "Account");

            var options = new AppointmentsIndexViewModel();

            DateTime now = PhilippineNow;

            string ownerName =
                $"{user.FirstName} {user.LastName}".Trim();

            // Always use the actual account owner's Health ID.

            model.BarangayHealthId = user.BarangayHealthId;
            model.ResidentName = ownerName;

            ModelState.Remove("Request.BarangayHealthId");
            ModelState.Remove("Request.ResidentName");

            if (string.IsNullOrWhiteSpace(model.BarangayHealthId))
            {
                ModelState.AddModelError(
                    "Request.BarangayHealthId",
                    "Your account does not have a Barangay Health ID."
                );
            }

            // Support both frontend and backend booking fields.

            string patientType = model.PatientType;

            string? relationship = model.Relationship?.Trim();

            // Self or Other Person.

            if (patientType == "Self")
            {
                model.PatientName = ownerName;
                relationship = null;
                model.Relationship = null;

                ModelState.Remove("Request.PatientName");
                ModelState.Remove("Request.Relationship");
                ModelState.Remove("Request.PatientRelationship");
            }
            else if (patientType == "Other")
            {
                model.PatientName = model.PatientName?.Trim();

                if (string.IsNullOrWhiteSpace(relationship))
                {
                    ModelState.AddModelError(
                        "Request.Relationship",
                        "Please enter your relationship to the patient."
                    );
                }
                else if (relationship.Length > 50)
                {
                    ModelState.AddModelError(
                        "Request.Relationship",
                        "Relationship must not exceed 50 characters."
                    );
                }
            }
            else
            {
                ModelState.AddModelError(
                    "Request.PatientType",
                    "Please select Self or Other Person."
                );
            }

            if (string.IsNullOrWhiteSpace(model.PatientName))
            {
                ModelState.AddModelError(
                    "Request.PatientName",
                    "Please enter the patient's name."
                );
            }
            else if (model.PatientName.Length > 100)
            {
                ModelState.AddModelError(
                    "Request.PatientName",
                    "Patient name must not exceed 100 characters."
                );
            }

            // Validate request details.

            if (string.IsNullOrWhiteSpace(model.RequestDetails))
            {
                ModelState.AddModelError(
                    "Request.RequestDetails",
                    "Please enter the medicine or request details."
                );
            }
            else if (model.RequestDetails.Trim().Length > 300)
            {
                ModelState.AddModelError(
                    "Request.RequestDetails",
                    "Request details must not exceed 300 characters."
                );
            }

            // Validate claim date.

            if (model.PreferredClaimDate.Date < now.Date)
            {
                ModelState.AddModelError(
                    "Request.PreferredClaimDate",
                    "Claim date cannot be in the past."
                );
            }

            // Validate claim method.

            if (!options.ClaimMethodOptions.Contains(model.ClaimMethod))
            {
                ModelState.AddModelError(
                    "Request.ClaimMethod",
                    "Please choose a valid claim method."
                );
            }

            // FE-24 / BE-15: Pickup time.

            string? pickupTime =
                string.IsNullOrWhiteSpace(model.PickupTimeSlot)
                    ? model.PickupTime
                    : model.PickupTimeSlot;

            bool validSlot =
                options.TimeSlotOptions.Contains(pickupTime ?? "");

            if (!validSlot)
            {
                ModelState.AddModelError(
                    "Request.PickupTimeSlot",
                    "Please choose a valid pickup time."
                );
            }

            if (validSlot &&
                model.PreferredClaimDate.Date == now.Date &&
                IsPastTimeSlot(pickupTime, now.TimeOfDay))
            {
                ModelState.AddModelError(
                    "Request.PickupTimeSlot",
                    "That pickup time has already passed. " +
                    "Please choose another time or date."
                );
            }

            // Validate optional notes.

            string? notes = string.IsNullOrWhiteSpace(model.Notes)
                ? null
                : model.Notes.Trim();

            if (notes != null && notes.Length > 300)
            {
                ModelState.AddModelError(
                    "Request.Notes",
                    "Notes must not exceed 300 characters."
                );
            }

            // Preserve teammate's separate prescription reference.

            string? prescriptionRef =
                string.IsNullOrWhiteSpace(model.PrescriptionRef)
                    ? null
                    : model.PrescriptionRef.Trim();

            // Validate assistance service.

            bool serviceExists = await _db.Services.AnyAsync(s =>
                s.ServiceId == model.ServiceId &&
                s.Category == ServiceSeeder.AssistanceCategory);

            if (!serviceExists)
            {
                ModelState.AddModelError(
                    "Request.ServiceId",
                    "Please choose a valid assistance type."
                );
            }

            // Return validation errors.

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
                    : "Please check the request form.";

                return RedirectToAction("Index", "Appointments");
            }

            // Save both frontend and backend booking information.

            var request = new AssistanceRequest
            {
                UserId = userId,
                ServiceId = model.ServiceId,
                Details = model.RequestDetails.Trim(),
                ClaimMethod = model.ClaimMethod,
                ClaimDate = model.PreferredClaimDate.Date,

                PickupTimeSlot = pickupTime,
                PickupTime = pickupTime,

                Notes = notes,
                PrescriptionRef = prescriptionRef,

                PatientType = patientType,
                BookingFor = patientType,

                PatientName = model.PatientName!.Trim(),

                Relationship = relationship,
                PatientRelationship = relationship,

                AccountBarangayHealthId = user.BarangayHealthId,

                Status = RequestStatus.Pending,

                Code = Guid.NewGuid()
                    .ToString("N")
                    .Substring(0, 20)
            };

            await using var transaction =
                await _db.Database.BeginTransactionAsync();

            _db.AssistanceRequests.Add(request);

            await _db.SaveChangesAsync();

            request.Code =
                $"REQ-{PhilippineNow.Year}-{request.RequestId:D3}";

            await NotificationHelper.AddAsync(
                _db,
                userId,
                NotificationType.Medicine,
                "Request submitted",
                $"Your request {request.Code} is pending confirmation. " +
                $"Preferred claim date: {request.ClaimDate:MMM d, yyyy}. " +
                $"Preferred pickup time: {pickupTime}.",
                request.RequestId
            );

            await _db.SaveChangesAsync();

            await transaction.CommitAsync();

            TempData["Success"] =
                $"Request submitted! Reference: {request.Code}";

            return RedirectToAction("Mine", "Appointments");
        }

        // GET /Requests/Details/5

        public async Task<IActionResult> Details(int id)
        {
            var request = await _db.AssistanceRequests
                .Include(r => r.Service)
                .FirstOrDefaultAsync(r =>
                    r.RequestId == id &&
                    r.UserId == CurrentUserId);

            if (request == null)
                return NotFound();

            // Support both older and newer request records.

            string patientType =
                string.IsNullOrWhiteSpace(request.PatientType)
                    ? (request.BookingFor == "Other" ? "Other" : "Self")
                    : request.PatientType;

            string? relationship =
                patientType == "Other"
                    ? (
                        string.IsNullOrWhiteSpace(request.Relationship)
                            ? request.PatientRelationship
                            : request.Relationship
                      )
                    : null;

            string? pickupTime =
                string.IsNullOrWhiteSpace(request.PickupTimeSlot)
                    ? request.PickupTime
                    : request.PickupTimeSlot;

            string pickupDetails =
                string.IsNullOrWhiteSpace(pickupTime)
                    ? request.ClaimMethod
                    : $"{pickupTime} — {request.ClaimMethod}";

            var vm = new AppointmentDetailsViewModel
            {
                Code = request.Code,

                ServiceCategory =
                    request.Service?.Category ?? "",

                SpecificService =
                    request.Service?.ServiceName ?? "",

                Name = string.IsNullOrWhiteSpace(request.PatientName)
                    ? CurrentName
                    : request.PatientName,

                BarangayHealthId =
                    string.IsNullOrWhiteSpace(request.AccountBarangayHealthId)
                        ? CurrentHealthId
                        : request.AccountBarangayHealthId,

                Date = request.ClaimDate,
                TimeSlot = pickupDetails,
                Details = request.Details,
                Location = request.ClaimMethod,
                Status = StatusText(request.Status),

                BookingFor = patientType,
                PatientRelationship = relationship,
                PickupTime = pickupTime,
                Notes = request.Notes,
                PrescriptionRef = request.PrescriptionRef
            };

            ViewData["PatientType"] = patientType;
            ViewData["Relationship"] = relationship;
            ViewData["RequestNotes"] = request.Notes;
            ViewData["PrescriptionRef"] = request.PrescriptionRef;
            ViewData["IsAssistanceRequest"] = true;

            return PartialView(
                "~/Views/Appointments/_AppointmentDetails.cshtml",
                vm
            );
        }

        // POST /Requests/Cancel/5

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var request = await _db.AssistanceRequests
                .FirstOrDefaultAsync(r =>
                    r.RequestId == id &&
                    r.UserId == CurrentUserId);

            if (request == null)
                return NotFound();

            if (request.Status != RequestStatus.Pending)
            {
                TempData["Error"] =
                    "Only pending requests can be cancelled.";

                return RedirectToAction("Mine", "Appointments");
            }

            request.Status = RequestStatus.Cancelled;

            await NotificationHelper.AddAsync(
                _db,
                CurrentUserId,
                NotificationType.Medicine,
                "Request cancelled",
                $"You cancelled request {request.Code}.",
                request.RequestId
            );

            await _db.SaveChangesAsync();

            TempData["Success"] =
                $"Request {request.Code} has been cancelled.";

            return RedirectToAction("Mine", "Appointments");
        }

        // Helpers

        private static bool IsPastTimeSlot(
            string? timeSlot,
            TimeSpan now)
        {
            if (string.IsNullOrWhiteSpace(timeSlot))
                return true;

            if (timeSlot.StartsWith(
                "Morning",
                StringComparison.OrdinalIgnoreCase))
            {
                return now >= new TimeSpan(11, 0, 0);
            }

            if (timeSlot.StartsWith(
                "Afternoon",
                StringComparison.OrdinalIgnoreCase))
            {
                return now >= new TimeSpan(16, 0, 0);
            }

            return false;
        }

        private static string StatusText(RequestStatus status)
        {
            if (status == RequestStatus.ReadyForPickup)
                return "Ready for Pickup";

            return status.ToString();
        }
    }
}