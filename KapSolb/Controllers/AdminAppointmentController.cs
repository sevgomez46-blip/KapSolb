using KapSolb.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KapSolb.Controllers
{
    public class AdminAppointmentController : Controller
    {
        // TEMPORARY sample data, same as the Figma.
        // Lucernas will replace this with AdminAppointmentService + the database.
        private static readonly List<AppointmentCardViewModel> _appointments = new()
        {
            new() { Id = 14, Code = "APT-2026-014", PatientName = "Maria Santos", ServiceName = "General Consultation", DoctorName = "Dr. Cruz",  Start = DateTime.Today.AddHours(9.5),   Status = "Confirmed" },
            new() { Id = 15, Code = "APT-2026-015", PatientName = "Carlo Reyes",  ServiceName = "Pediatrics",           DoctorName = "Dr. Lim",   Start = DateTime.Today.AddHours(10.25), Status = "Pending" },
            new() { Id = 16, Code = "APT-2026-016", PatientName = "Ana Cruz",     ServiceName = "Prenatal Checkup",     DoctorName = "Dr. Reyes", Start = DateTime.Today.AddHours(11),    Status = "Confirmed" },
            new() { Id = 17, Code = "APT-2026-017", PatientName = "Luis Garcia",  ServiceName = "Follow-up",            DoctorName = "Dr. Cruz",  Start = DateTime.Today.AddDays(1).AddHours(8), Status = "Pending" },
        };

        private static readonly List<string> _services = new()
        {
            "General Consultation", "Pediatrics", "Prenatal Checkup", "Follow-up", "Vaccination"
        };

        private static readonly List<string> _doctors = new()
        {
            "Dr. Cruz (General Practitioner)", "Dr. Lim (Pediatrician)", "Dr. Reyes (OB-GYN)"
        };

        // ---------- PAGE ----------
        [HttpGet]
        public IActionResult Index(string? search, string? status)
        {
            return View(BuildPage(search, status, new NewAppointmentViewModel()));
        }

        // ---------- NEW APPOINTMENT ----------
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Create([Bind(Prefix = "NewAppointment")] NewAppointmentViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewData["ShowNewModal"] = true;
                return View("Index", BuildPage(null, null, model));
            }

            var nextId = _appointments.Max(a => a.Id) + 1;
            _appointments.Add(new AppointmentCardViewModel
            {
                Id = nextId,
                Code = $"APT-{DateTime.Today.Year}-{nextId:000}",
                PatientName = model.PatientName.Trim(),
                ServiceName = model.Service,
                DoctorName = model.Doctor.Split(" (")[0],
                Start = model.ScheduledAt!.Value,
                Status = "Pending"
            });

            TempData["Success"] = model.SendSmsReminder
                ? "Appointment saved. SMS reminder will be sent to the patient."
                : "Appointment saved.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- APPROVE ----------
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Approve(int id)
        {
            var appt = _appointments.Find(a => a.Id == id);
            if (appt == null) return NotFound();

            appt.Status = "Confirmed";
            TempData["Success"] = $"Appointment #{appt.Code} approved.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- RESCHEDULE ----------
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Reschedule(int id, DateTime newSchedule)
        {
            var appt = _appointments.Find(a => a.Id == id);
            if (appt == null) return NotFound();

            if (newSchedule < DateTime.Now)
            {
                TempData["Error"] = "Choose a future date and time.";
                return RedirectToAction(nameof(Index));
            }

            appt.Start = newSchedule;
            appt.Status = "Rescheduled";
            TempData["Success"] = $"Appointment #{appt.Code} moved to {appt.ScheduleText}.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- helper ----------
        private static AdminAppointmentsViewModel BuildPage(string? search, string? status, NewAppointmentViewModel form)
        {
            var list = _appointments.Where(a => a.Start >= DateTime.Today);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                list = list.Where(a =>
                    a.PatientName.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                    a.Code.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                    a.ServiceName.Contains(s, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(status))
                list = list.Where(a => a.Status == status);

            return new AdminAppointmentsViewModel
            {
                Appointments = list.OrderBy(a => a.Start).ToList(),
                PendingCount = _appointments.Count(a => a.Status == "Pending"),
                TodayCount = _appointments.Count(a => a.IsToday),
                ConfirmedCount = _appointments.Count(a => a.Status == "Confirmed"),
                RescheduledCount = _appointments.Count(a => a.Status == "Rescheduled"),
                Search = search,
                Status = status,
                NewAppointment = form,
                Services = _services,
                Doctors = _doctors
            };
        }
    }
}