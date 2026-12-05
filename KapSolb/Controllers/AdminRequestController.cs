using System.Security.Claims;
using KapSolb.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = KapSolb.Services.AuthenticationService.AdminScheme)]   // <-- your admin scheme name
    public class AdminRequestController : Controller
    {
        private readonly IAdminAppointmentService _service;

        public AdminRequestController(IAdminAppointmentService service)
        {
            _service = service;
        }

        private int CurrentAdminId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<IActionResult> Index(string? status)
        {
            ViewData["Status"] = status;
            var requests = await _service.GetRequestsAsync(status);
            return View(requests);   // @model List<KapSolb.Models.AssistanceRequest>
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkReady(int id)
        {
            var ok = await _service.MarkReadyAsync(id, CurrentAdminId);
            if (ok) TempData["Success"] = "Request marked as Ready for Pickup.";
            else TempData["Error"] = "Only pending requests can be marked ready.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkClaimed(int id)
        {
            var (ok, message) = await _service.MarkClaimedAsync(id, CurrentAdminId);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index));
        }
    }
}