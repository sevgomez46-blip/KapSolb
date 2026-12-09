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

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        private string CurrentName => User.FindFirstValue(ClaimTypes.Name) ?? "";
        private string CurrentHealthId => User.FindFirstValue("HealthId") ?? "";

        // POST /Requests/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(Prefix = "Request")] RequestAssistanceViewModel model)
        {
            var options = new AppointmentsIndexViewModel();

            if (model.PreferredClaimDate.Date < DateTime.Today)
            {
                ModelState.AddModelError("Request.PreferredClaimDate", "Claim date cannot be in the past.");
            }

            if (!options.ClaimMethodOptions.Contains(model.ClaimMethod))
            {
                ModelState.AddModelError("Request.ClaimMethod", "Please choose a valid claim method.");
            }

            // BE-15: pickup time must be one of our slots
            if (!options.TimeSlotOptions.Contains(model.PickupTime ?? ""))
            {
                ModelState.AddModelError("Request.PickupTime", "Please choose a valid pickup time.");
            }
            // BE-14 (requests): no slot that has already passed today
            else if (model.PreferredClaimDate.Date == DateTime.Today)
            {
                int hourNow = DateTime.Now.Hour;
                bool isMorning = model.PickupTime!.StartsWith("Morning");
                bool passed = isMorning ? hourNow >= 11 : hourNow >= 16;

                if (passed)
                {
                    ModelState.AddModelError("Request.PickupTime",
                        "That pickup time has already passed today. Please choose a later slot or another day.");
                }
            }

            // BE-13: For Self / For Other
            string bookingFor = model.BookingFor == "Other" ? "Other" : "Self";
            string? patientName = null;
            string? relationship = null;

            if (bookingFor == "Other")
            {
                patientName = (model.PatientName ?? "").Trim();
                relationship = model.PatientRelationship;

                if (string.IsNullOrWhiteSpace(patientName))
                {
                    ModelState.AddModelError("Request.PatientName", "Please enter the patient's full name.");
                }
                else if (patientName.Length > 100)
                {
                    patientName = patientName.Substring(0, 100);
                }

                if (string.IsNullOrEmpty(relationship) || !options.RelationshipOptions.Contains(relationship))
                {
                    ModelState.AddModelError("Request.PatientRelationship", "Please choose your relationship to the patient.");
                }
            }

            bool serviceExists = await _db.Services.AnyAsync(s =>
                s.ServiceId == model.ServiceId &&
                s.Category == ServiceSeeder.AssistanceCategory);

            if (!serviceExists)
            {
                ModelState.AddModelError("Request.ServiceId", "Please choose a valid assistance type.");
            }

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors);
                TempData["Error"] = errors.First().ErrorMessage;
                return RedirectToAction("Index", "Appointments");
            }

            var request = new AssistanceRequest();
            request.UserId = CurrentUserId;          // owner always comes from the login
            request.ServiceId = model.ServiceId;
            request.Details = model.RequestDetails.Trim();
            request.ClaimMethod = model.ClaimMethod;
            request.ClaimDate = model.PreferredClaimDate.Date;
            request.Status = RequestStatus.Pending;

            // BE-15 / BE-16
            request.PickupTime = model.PickupTime;
            request.Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim();
            request.PrescriptionRef = string.IsNullOrWhiteSpace(model.PrescriptionRef) ? null : model.PrescriptionRef.Trim();

            // BE-13 (Self = name comes from the account, not the form)
            request.BookingFor = bookingFor;
            request.PatientName = bookingFor == "Other" ? patientName : CurrentName;
            request.PatientRelationship = relationship;

            // Unique temporary code (Code must be unique); replaced right after saving
            request.Code = Guid.NewGuid().ToString("N").Substring(0, 20);

            _db.AssistanceRequests.Add(request);
            await _db.SaveChangesAsync();

            request.Code = $"REQ-{DateTime.Now.Year}-{request.RequestId:D3}";
            await NotificationHelper.AddAsync(_db, CurrentUserId, NotificationType.Medicine,
                "Request submitted",
                $"Your request {request.Code} is pending. Claim: {request.ClaimDate:MMM d, yyyy}, {request.PickupTime}.",
                request.RequestId);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Request submitted! Reference: {request.Code}";
            return RedirectToAction("Mine", "Appointments");
        }

        // GET /Requests/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var request = await _db.AssistanceRequests
                .Include(r => r.Service)
                .FirstOrDefaultAsync(r => r.RequestId == id && r.UserId == CurrentUserId);

            if (request == null) return NotFound();

            bool forOther = request.BookingFor == "Other";

            var vm = new AppointmentDetailsViewModel();
            vm.Code = request.Code;
            vm.ServiceCategory = request.Service?.Category ?? "";
            vm.SpecificService = request.Service?.ServiceName ?? "";
            vm.Name = forOther ? (request.PatientName ?? "") : CurrentName;
            vm.BarangayHealthId = CurrentHealthId;
            vm.Date = request.ClaimDate;
            vm.TimeSlot = request.PickupTime;
            vm.Details = request.Details;
            vm.Location = request.ClaimMethod;
            vm.Status = StatusText(request.Status);

            // BE-13 / BE-15 / BE-16
            vm.BookingFor = forOther ? "Other" : "Self";   // old rows (empty) = Self
            vm.PatientRelationship = forOther ? request.PatientRelationship : null;
            vm.PickupTime = request.PickupTime;
            vm.Notes = request.Notes;
            vm.PrescriptionRef = request.PrescriptionRef;

            // Reuses the appointment details popup (same ViewModel)
            return PartialView("~/Views/Appointments/_AppointmentDetails.cshtml", vm);
        }

        // POST /Requests/Cancel/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var request = await _db.AssistanceRequests
                .FirstOrDefaultAsync(r => r.RequestId == id && r.UserId == CurrentUserId);

            if (request == null) return NotFound();

            if (request.Status != RequestStatus.Pending)
            {
                TempData["Error"] = "Only pending requests can be cancelled.";
                return RedirectToAction("Mine", "Appointments");
            }

            request.Status = RequestStatus.Cancelled;
            await NotificationHelper.AddAsync(_db, CurrentUserId, NotificationType.Medicine,
                "Request cancelled",
                $"You cancelled request {request.Code}.",
                request.RequestId);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Request {request.Code} has been cancelled.";
            return RedirectToAction("Mine", "Appointments");
        }

        private static string StatusText(RequestStatus status)
        {
            if (status == RequestStatus.ReadyForPickup) return "Ready for Pickup";
            return status.ToString();
        }
    }
}
