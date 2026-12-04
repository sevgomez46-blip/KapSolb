using KapSolb.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = "AdminCookie")]
    public class StatisticsController : Controller
    {
        private readonly IStatisticsService _stats;

        public StatisticsController(IStatisticsService stats)
        {
            _stats = stats;
        }

        // View: @model KapSolb.ViewModels.StatisticsViewModel
        [HttpGet]
        public async Task<IActionResult> Index(string? period, string? department)
        {
            return View(await _stats.GetStatisticsAsync(period, department));
        }

        // Same data as JSON for charts.js: /Statistics/Data?period=This Year
        [HttpGet]
        public async Task<IActionResult> Data(string? period, string? department)
        {
            return Json(await _stats.GetStatisticsAsync(period, department));
        }
    }
}