using System.Security.Claims;
using KapSolb.Services.Interfaces;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = "AdminCookie")]
    public class AdminAppointmentController : Controller
    {
        // Booking hours (4:00 PM is the last slot). Keep the same values in the view.
        private static readonly TimeSpan OpeningTime = new TimeSpan(8, 0, 0);
        private static readonly TimeSpan LastSlot = new TimeSpan(16, 0, 0);
        private const string HoursMessage = "Pick a time from 8:00 AM to 4:00 PM.";

        private readonly IAdminAppointmentService _service;

        public AdminAppointmentController(IAdminAppointmentService service)
        {
            _service = service;
        }

        private int CurrentAdminId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<IActionResult> Index(string? search, string? status)
        {
            var vm = await _service.GetAppointmentsPageAsync(search, status);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id, string? returnStatus)
        {
            var ok = await _service.ApproveAsync(id, CurrentAdminId);
            SetMessage(ok, "Appointment approved. The patient was notified.", "Only pending appointments can be approved.");
            return BackToList(returnStatus);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reschedule(RescheduleViewModel model, string? returnStatus)
        {
            if (model.NewSchedule == null)
            {
                TempData["Error"] = "Choose a new date and time.";
                return BackToList(returnStatus);
            }
            if (string.IsNullOrWhiteSpace(model.Reason))
            {
                TempData["Error"] = "Write a reason for the patient.";
                return BackToList(returnStatus);
            }
            if (model.NewSchedule.Value < DateTime.Now)
            {
                TempData["Error"] = "Pick a future date and time.";
                return BackToList(returnStatus);
            }
            if (!IsWithinHours(model.NewSchedule.Value))
            {
                TempData["Error"] = HoursMessage;
                return BackToList(returnStatus);
            }

            var ok = await _service.RescheduleAsync(model.Id, model.NewSchedule.Value, CurrentAdminId, model.Reason);
            SetMessage(ok, "Appointment rescheduled. The patient was notified with your reason.",
                "This appointment can't be rescheduled.");
            return BackToList(returnStatus);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, string? reason, string? returnStatus)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "Write a reason for cancelling.";
                return BackToList(returnStatus);
            }

            var ok = await _service.CancelAsync(id, CurrentAdminId, reason);
            SetMessage(ok, "Appointment cancelled. The patient was notified with your reason.",
                "This appointment can't be cancelled.");
            return BackToList(returnStatus);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id, string? returnStatus)
        {
            var ok = await _service.CompleteAsync(id);
            SetMessage(ok, "Appointment marked as completed.", "Only confirmed appointments can be completed.");
            return BackToList(returnStatus);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(Prefix = "NewAppointment")] NewAppointmentViewModel model)
        {
            if (model.ScheduledAt != null && model.ScheduledAt.Value < DateTime.Now)
            {
                ModelState.AddModelError("NewAppointment.ScheduledAt", "Pick a future date and time.");
            }
            else if (model.ScheduledAt != null && !IsWithinHours(model.ScheduledAt.Value))
            {
                ModelState.AddModelError("NewAppointment.ScheduledAt", HoursMessage);
            }

            if (ModelState.IsValid)
            {
                var (ok, message) = await _service.CreateAsync(model, CurrentAdminId);
                if (ok)
                {
                    TempData["Success"] = message;
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("NewAppointment.PatientName", message);
            }

            var vm = await _service.GetAppointmentsPageAsync(null, null);
            vm.NewAppointment = model;
            ViewData["ShowNewModal"] = true;
            return View("Index", vm);
        }

        private static bool IsWithinHours(DateTime value)
        {
            return value.TimeOfDay >= OpeningTime && value.TimeOfDay <= LastSlot;
        }

        // Go back to the same filter the admin was looking at
        private IActionResult BackToList(string? returnStatus) =>
            RedirectToAction(nameof(Index), new { status = string.IsNullOrWhiteSpace(returnStatus) ? null : returnStatus });

        private void SetMessage(bool ok, string success, string error)
        {
            if (ok) TempData["Success"] = success;
            else TempData["Error"] = error;
        }
    }
}