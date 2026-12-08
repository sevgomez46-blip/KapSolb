using System.Security.Claims;
using KapSolb.Services.Interfaces;
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = "AdminCookie")]   // <-- your admin scheme name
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
        public async Task<IActionResult> Approve(int id)
        {
            var ok = await _service.ApproveAsync(id, CurrentAdminId);
            SetMessage(ok, "Appointment approved.", "This appointment can't be approved.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reschedule(RescheduleViewModel model)
        {
            if (!ModelState.IsValid || model.NewSchedule == null)
            {
                TempData["Error"] = "Choose a new date and time.";
                return RedirectToAction(nameof(Index));
            }
            if (model.NewSchedule.Value < DateTime.Now)
            {
                TempData["Error"] = "Pick a future date and time.";
                return RedirectToAction(nameof(Index));
            }
            if (!IsWithinHours(model.NewSchedule.Value))
            {
                TempData["Error"] = HoursMessage;
                return RedirectToAction(nameof(Index));
            }

            var ok = await _service.RescheduleAsync(model.Id, model.NewSchedule.Value, CurrentAdminId);
            SetMessage(ok, "Appointment rescheduled.", "This appointment can't be rescheduled.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var ok = await _service.CancelAsync(id);
            SetMessage(ok, "Appointment cancelled.", "This appointment can't be cancelled.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id)
        {
            var ok = await _service.CompleteAsync(id);
            SetMessage(ok, "Appointment marked as completed.", "Only confirmed appointments can be completed.");
            return RedirectToAction(nameof(Index));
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

        private void SetMessage(bool ok, string success, string error)
        {
            if (ok) TempData["Success"] = success;
            else TempData["Error"] = error;
        }
    }
}