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
            var claimOptions = new AppointmentsIndexViewModel().ClaimMethodOptions;

            if (model.PreferredClaimDate.Date < DateTime.Today)
            {
                ModelState.AddModelError("Request.PreferredClaimDate", "Claim date cannot be in the past.");
            }

            if (!claimOptions.Contains(model.ClaimMethod))
            {
                ModelState.AddModelError("Request.ClaimMethod", "Please choose a valid claim method.");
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
            request.UserId = CurrentUserId;
            request.ServiceId = model.ServiceId;
            request.Details = model.RequestDetails.Trim();
            request.ClaimMethod = model.ClaimMethod;
            request.ClaimDate = model.PreferredClaimDate.Date;
            request.Status = RequestStatus.Pending;

            // Unique temporary code (Code must be unique); replaced right after saving
            request.Code = Guid.NewGuid().ToString("N").Substring(0, 20);

            _db.AssistanceRequests.Add(request);
            await _db.SaveChangesAsync();

            request.Code = $"REQ-{DateTime.Now.Year}-{request.RequestId:D3}";
            await NotificationHelper.AddAsync(_db, CurrentUserId, NotificationType.Medicine,
                "Request submitted",
                $"Your request {request.Code} is pending. Preferred claim date: {request.ClaimDate:MMM d, yyyy}.",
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

            var vm = new AppointmentDetailsViewModel();
            vm.Code = request.Code;
            vm.ServiceCategory = request.Service?.Category ?? "";
            vm.SpecificService = request.Service?.ServiceName ?? "";
            vm.Name = CurrentName;
            vm.BarangayHealthId = CurrentHealthId;
            vm.Date = request.ClaimDate;
            vm.TimeSlot = null;
            vm.Details = request.Details;
            vm.Location = request.ClaimMethod;
            vm.Status = StatusText(request.Status);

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