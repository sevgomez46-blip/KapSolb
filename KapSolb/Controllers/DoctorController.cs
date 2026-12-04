using KapSolb.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KapSolb.Controllers
{
    public class DoctorController : Controller
    {
        // TEMPORARY sample data (same as the Figma). The backend will replace this with DoctorService + the database.
        private static readonly List<DoctorCardViewModel> _doctors = new()
        {
            new() { Id = 1, Name = "Dr. Cruz",     Specialty = "General Practitioner", Department = "General Medicine", Room = "Room 1",       Days = Week(), Hours = "8:00 AM - 5:00 PM",  IsAvailable = true },
            new() { Id = 2, Name = "Dr. Reyes",    Specialty = "OB-GYN",               Department = "OB-GYN",           Room = "Room 2",       Days = Week(), Hours = "1:00 PM - 5:00 PM",  IsAvailable = true },
            new() { Id = 3, Name = "Nurse Marie",  Specialty = "Immunization",         Department = "General Medicine", Room = "Vaccine Room", Days = Week(), Hours = "8:00 AM - 12:00 PM", IsAvailable = true },
            new() { Id = 4, Name = "Dr. Santos",   Specialty = "Pediatrics",           Department = "Pediatrics",       Room = "Room 3",       Days = Week(), Hours = "8:00 AM - 5:00 PM",  IsAvailable = false, Note = "On leave until Nov 30" },
            new() { Id = 5, Name = "Dr. Lim",      Specialty = "Dentist",              Department = "General Medicine", Room = "Room 4",       Days = Week(), Hours = "9:00 AM - 3:00 PM",  IsAvailable = true },
            new() { Id = 6, Name = "Dr. Bautista", Specialty = "Internal Medicine",    Department = "General Medicine", Room = "Room 5",       Days = Week(), Hours = "8:00 AM - 5:00 PM",  IsAvailable = false },
        };

        private static readonly List<string> _departments = new() { "General Medicine", "OB-GYN", "Pediatrics" };

        private static List<string> Week() => new() { "Mon", "Tue", "Wed", "Thu", "Fri" };

        // ---------- PAGE ----------
        [HttpGet]
        public IActionResult Index(string? dept)
        {
            return View(BuildPage(dept, new DoctorFormViewModel()));
        }

        // ---------- ADD DOCTOR ----------
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Create([Bind(Prefix = "NewDoctor")] DoctorFormViewModel model)
        {
            if (!_departments.Contains(model.Department))
                ModelState.AddModelError("NewDoctor.Department", "Choose a department.");

            if (!ModelState.IsValid)
            {
                ViewData["ShowModal"] = "new";
                return View("Index", BuildPage(null, model));
            }

            var nextId = _doctors.Max(d => d.Id) + 1;
            _doctors.Add(new DoctorCardViewModel
            {
                Id = nextId,
                Name = model.FullName.Trim(),
                Specialty = model.Department,
                Department = model.Department,
                Room = $"Room {nextId}",
                Days = Week(),
                Hours = model.Hours.Trim(),
                IsAvailable = model.IsAvailable
            });

            TempData["Success"] = $"{model.FullName.Trim()} was added.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- EDIT SCHEDULE ----------
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult SaveSchedule(EditScheduleViewModel model)
        {
            var doc = _doctors.Find(d => d.Id == model.Id);
            if (doc == null) return NotFound();

            if (model.Days.Count == 0 || string.IsNullOrWhiteSpace(model.Hours))
            {
                TempData["Error"] = "Pick at least one working day and enter the hours.";
                return RedirectToAction(nameof(Index));
            }

            var week = Week();
            doc.Days = model.Days.Where(week.Contains).ToList();
            doc.Hours = model.Hours.Trim();

            TempData["Success"] = $"{doc.Name}'s schedule was updated.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- AVAILABLE / UNAVAILABLE TOGGLE ----------
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Toggle(int id)
        {
            var doc = _doctors.Find(d => d.Id == id);
            if (doc == null) return NotFound();

            doc.IsAvailable = !doc.IsAvailable;
            if (doc.IsAvailable) doc.Note = null;

            return RedirectToAction(nameof(Index));
        }

        // ---------- helper ----------
        private static DoctorsViewModel BuildPage(string? dept, DoctorFormViewModel form)
        {
            IEnumerable<DoctorCardViewModel> list = _doctors;
            if (!string.IsNullOrWhiteSpace(dept))
                list = list.Where(d => d.Department == dept);

            return new DoctorsViewModel
            {
                Doctors = list.ToList(),
                Departments = _departments,
                Department = dept,
                OnDutyCount = _doctors.Count(d => d.IsAvailable),
                TodayText = DateTime.Today.ToString("MMM d, yyyy"),
                NewDoctor = form
            };
        }
    }
}