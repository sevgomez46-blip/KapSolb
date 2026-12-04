using KapSolb.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KapSolb.Controllers
{
    public class AnnouncementController : Controller
    {
        // TEMPORARY sample data (same as the Figma). The backend will replace this with the database.
        private static readonly List<AnnouncementCardViewModel> _items = new()
        {
            new() { Id = 1, Type = "Advisory", Date = new DateTime(2026, 11, 27), Title = "Free Flu & Booster Drive",
                    Message = "Barangay Health Center will hold a free flu and booster vaccination drive. Please bring your Barangay ID." },
            new() { Id = 2, Type = "Urgent",   Date = new DateTime(2026, 11, 26), Title = "Dengue Alert: Clean Your Surroundings",
                    Message = "Cases are rising in our area. Remove stagnant water and report fever to the health center." },
            new() { Id = 3, Type = "Event",    Date = new DateTime(2026, 11, 24), Title = "Prenatal Care Week",
                    Message = "Free prenatal check-ups and vitamins for expecting mothers every afternoon this week." },
            new() { Id = 4, Type = "Advisory", Date = new DateTime(2026, 11, 22), Title = "Holiday Clinic Schedule",
                    Message = "The clinic will have adjusted hours on Dec 24-25 and Dec 31 - Jan 1. Emergency cases accepted." },
        };

        private static readonly List<string> _types = new() { "Advisory", "Event", "Urgent" };

        // ---------- PAGE ----------
        [HttpGet]
        public IActionResult Index(string? search, string? type)
        {
            return View(BuildPage(search, type, new AnnouncementFormViewModel()));
        }

        // ---------- NEW / EDIT (same pop-up) ----------
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Save([Bind(Prefix = "Form")] AnnouncementFormViewModel model)
        {
            if (!_types.Contains(model.Type))
                ModelState.AddModelError("Form.Type", "Choose a type.");

            if (!ModelState.IsValid)
            {
                ViewData["ShowModal"] = "form";
                return View("Index", BuildPage(null, null, model));
            }

            if (model.Id == null)
            {
                var nextId = _items.Count == 0 ? 1 : _items.Max(a => a.Id) + 1;
                _items.Add(new AnnouncementCardViewModel
                {
                    Id = nextId,
                    Title = model.Title.Trim(),
                    Type = model.Type,
                    Message = model.Message.Trim(),
                    Date = DateTime.Today
                });
                TempData["Success"] = model.SendSms
                    ? "Announcement published. SMS notification will be sent to residents."
                    : "Announcement published.";
            }
            else
            {
                var item = _items.Find(a => a.Id == model.Id);
                if (item == null) return NotFound();

                item.Title = model.Title.Trim();
                item.Type = model.Type;
                item.Message = model.Message.Trim();
                TempData["Success"] = "Announcement updated.";
            }

            return RedirectToAction(nameof(Index));
        }

        // ---------- DELETE ----------
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var item = _items.Find(a => a.Id == id);
            if (item == null) return NotFound();

            _items.Remove(item);
            TempData["Success"] = $"\"{item.Title}\" was removed.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- helper ----------
        private static AnnouncementsViewModel BuildPage(string? search, string? type, AnnouncementFormViewModel form)
        {
            IEnumerable<AnnouncementCardViewModel> list = _items;

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                list = list.Where(a => a.Title.Contains(s, StringComparison.OrdinalIgnoreCase)
                                    || a.Message.Contains(s, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(type))
                list = list.Where(a => a.Type == type);

            return new AnnouncementsViewModel
            {
                Items = list.OrderByDescending(a => a.Date).ToList(),
                Types = _types,
                Search = search,
                Type = type,
                ActiveCount = _items.Count,
                Form = form
            };
        }
    }
}