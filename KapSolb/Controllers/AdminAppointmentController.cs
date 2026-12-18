using System.Security.Claims;
using KapSolb.Models;
using KapSolb.Services.Interfaces;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = "AdminCookie")]
    public class AdminAppointmentController : Controller
    {
        private const string SlotPassedMessage = "That time slot has already passed. Pick a later slot or another day.";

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
            if (model.NewDate == null || !ClinicSlots.IsValid(model.TimeSlot))
            {
                TempData["Error"] = "Choose a new date and time slot.";
                return BackToList(returnStatus);
            }
            if (string.IsNullOrWhiteSpace(model.Reason))
            {
                TempData["Error"] = "Write a reason for the patient.";
                return BackToList(returnStatus);
            }
            if (!ClinicSlots.IsStillOpen(model.NewDate.Value, model.TimeSlot))
            {
                TempData["Error"] = SlotPassedMessage;
                return BackToList(returnStatus);
            }

            var ok = await _service.RescheduleAsync(model.Id, model.NewDate.Value, model.TimeSlot, CurrentAdminId, model.Reason);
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
            if (!string.IsNullOrEmpty(model.TimeSlot) && !ClinicSlots.IsValid(model.TimeSlot))
            {
                ModelState.AddModelError("NewAppointment.TimeSlot", "Choose a valid time slot.");
            }

            if (model.Date != null && model.Date.Value.Date < DateTime.Today)
            {
                ModelState.AddModelError("NewAppointment.Date", "Date cannot be in the past.");
            }
            else if (model.Date != null && ClinicSlots.IsValid(model.TimeSlot)
                     && !ClinicSlots.IsStillOpen(model.Date.Value, model.TimeSlot))
            {
                ModelState.AddModelError("NewAppointment.TimeSlot", SlotPassedMessage);
            }

            if (ModelState.IsValid)
            {
                var (ok, message) = await _service.CreateAsync(model, CurrentAdminId);
                if (ok)
                {
                    TempData["Success"] = message;
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError(string.Empty, message);
            }

            var vm = await _service.GetAppointmentsPageAsync(null, null);
            vm.NewAppointment = model;
            ViewData["ShowNewModal"] = true;
            return View("Index", vm);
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