using System.Security.Claims;
using KapSolb.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = "AdminCookie")]
    public class AdminRequestController : Controller
    {
        private readonly IAdminAppointmentService _service;

        public AdminRequestController(IAdminAppointmentService service)
        {
            _service = service;
        }

        private int CurrentAdminId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<IActionResult> Index(string? status, string? type)
        {
            return View(await _service.GetRequestsPageAsync(status, type));   // AdminRequestsPageViewModel
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddItem(int id, int medicineId, int quantity, string? returnStatus, string? returnType)
        {
            var (ok, message) = await _service.AddRequestItemAsync(id, medicineId, quantity);
            TempData[ok ? "Success" : "Error"] = message;
            return BackToList(returnStatus, returnType);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateItem(int itemId, int quantity, string? returnStatus, string? returnType)
        {
            var (ok, message) = await _service.UpdateRequestItemAsync(itemId, quantity);
            TempData[ok ? "Success" : "Error"] = message;
            return BackToList(returnStatus, returnType);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveItem(int itemId, string? returnStatus, string? returnType)
        {
            var (ok, message) = await _service.RemoveRequestItemAsync(itemId);
            TempData[ok ? "Success" : "Error"] = message;
            return BackToList(returnStatus, returnType);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string? reason, string? returnStatus, string? returnType)
        {
            var (ok, message) = await _service.RejectRequestAsync(id, CurrentAdminId, reason);
            TempData[ok ? "Success" : "Error"] = message;
            return BackToList(returnStatus, returnType);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkReady(int id, string? returnStatus, string? returnType)
        {
            var ok = await _service.MarkReadyAsync(id, CurrentAdminId);
            if (ok) TempData["Success"] = "Request marked as Ready for Pickup.";
            else TempData["Error"] = "Only pending requests can be marked ready.";
            return BackToList(returnStatus, returnType);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkClaimed(int id, string? returnStatus, string? returnType)
        {
            var (ok, message) = await _service.MarkClaimedAsync(id, CurrentAdminId);
            TempData[ok ? "Success" : "Error"] = message;
            return BackToList(returnStatus, returnType);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkNotClaimed(int id, string? reason, string? returnStatus, string? returnType)
        {
            var (ok, message) = await _service.MarkNotClaimedAsync(id, CurrentAdminId, reason);
            TempData[ok ? "Success" : "Error"] = message;
            return BackToList(returnStatus, returnType);
        }

        // Go back to the same status tab and request type
        private IActionResult BackToList(string? status, string? type) =>
            RedirectToAction(nameof(Index), new
            {
                status = string.IsNullOrWhiteSpace(status) ? null : status,
                type = string.IsNullOrWhiteSpace(type) ? null : type
            });
    }
}