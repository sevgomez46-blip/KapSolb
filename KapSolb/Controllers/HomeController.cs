using KapSolb.Data;
using KapSolb.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace KapSolb.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _db;

        public HomeController(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var announcements = await _db.Announcements
                .AsNoTracking()
                .OrderByDescending(a => a.PostedAt)
                .Take(3)
                .ToListAsync();

            var clinicSettings = await _db.ClinicSettings
                .AsNoTracking()
                .OrderBy(c => c.SettingId)
                .FirstOrDefaultAsync();

            ViewBag.ClinicSettings = clinicSettings;

            return View(announcements);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult Terms()
        {
            return View();
        }

        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id
                    ?? HttpContext.TraceIdentifier
            });
        }
    }
}