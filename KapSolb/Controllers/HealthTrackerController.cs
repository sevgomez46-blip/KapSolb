using Microsoft.AspNetCore.Mvc;

namespace KapSolb.Controllers
{
    public class HealthTrackerController : Controller
    {
        [HttpGet]
        public IActionResult Index()
        {
            return RedirectToAction(nameof(Bmi));
        }

        [HttpGet]
        public IActionResult Bmi()
        {
            return View();
        }

        [HttpGet]
        public IActionResult CalorieIntake()
        {
            return View();
        }
    }
}