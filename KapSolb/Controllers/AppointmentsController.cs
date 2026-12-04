using System.Security.Claims;
using KapSolb.Services;          // ← change if AuthenticationService is in another namespace
using KapSolb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KapSolb.Controllers
{
    [Authorize(AuthenticationSchemes = AuthenticationService.UserScheme)]
    public class AppointmentsController : Controller
    {
        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        private string CurrentName => User.FindFirstValue(ClaimTypes.Name) ?? "";
        private string CurrentHealthId => User.FindFirstValue("HealthId") ?? "";

        // GET /Appointments
        public IActionResult Index()
        {
            var book = new BookAppointmentViewModel { PreferredDate = DateTime.Today };
            var request = new RequestAssistanceViewModel { PreferredClaimDate = DateTime.Today };
            return View(BuildIndex(book, request));
        }

        // POST /Appointments/Book
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Book([Bind(Prefix = "Book")] BookAppointmentViewModel model)
        {
            var index = BuildIndex(model, null);

            if (model.PreferredDate.Date < DateTime.Today)
                ModelState.AddModelError("Book.PreferredDate", "Preferred date cannot be in the past.");

            if (!index.TimeSlotOptions.Contains(model.TimeSlot))
                ModelState.AddModelError("Book.TimeSlot", "Please choose a valid time slot.");

            if (!index.Services.Any(s => s.ServiceId == model.ServiceId))
                ModelState.AddModelError("Book.ServiceId", "Please choose a valid service.");

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please check the booking form.";
                return View("Index", index);
            }

            // TODO (service): save to database, generate APT code
            TempData["Success"] = "Appointment booked! Reference: APT-2026-015";
            return RedirectToAction(nameof(Mine));
        }

        // GET /Appointments/Mine
        public IActionResult Mine()
        {
            var items = SampleItems().OrderByDescending(i => i.Date).ToList();
            return View(items);
        }

        // GET /Appointments/Details/5
        public IActionResult Details(int id)
        {
            // TODO (service): load from DB; if null or record.UserId != CurrentUserId → NotFound()
            var item = SampleItems().FirstOrDefault(i => i.Id == id && !i.IsRequest);
            if (item == null) return NotFound();

            var parts = item.Title.Split(": ");   // sample-data shortcut only
            var vm = new AppointmentDetailsViewModel
            {
                Code = item.Code,
                ServiceCategory = parts[0],
                SpecificService = parts.Length > 1 ? parts[1] : "",
                Name = CurrentName,
                BarangayHealthId = CurrentHealthId,
                Date = item.Date,
                TimeSlot = item.TimeOrPlace,
                Details = item.Summary,
                Status = item.Status
            };
            return PartialView("_AppointmentDetails", vm);
        }

        // POST /Appointments/Cancel/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Cancel(int id)
        {
            // TODO (service): owner check + only Pending/Confirmed/Rescheduled
            TempData["Success"] = $"Appointment APT-2026-{id:D3} has been cancelled.";
            return RedirectToAction(nameof(Mine));
        }

        // POST /Appointments/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            // TODO (service): owner check + only Completed/Cancelled
            TempData["Success"] = $"Appointment APT-2026-{id:D3} was removed from your history.";
            return RedirectToAction(nameof(Mine));
        }

        // GET /Appointments/Directory
        public IActionResult Directory()
        {
            // TODO: read from the Doctors table (read-only)
            var vm = new DirectoryViewModel
            {
                Doctors =
                {
                    ("Dr. Maria Santos", "General Medicine", "Mon, Wed, Fri"),
                    ("Dr. Jose Reyes", "Pediatrics", "Tue, Thu"),
                    ("Dr. Liza Cruz", "OB-GYN", "Sat")
                },
                Hotlines =
                {
                    ("Emergency", "911"),
                    ("Barangay Health Center", "(sample) 0912-345-6789")
                },
                BhwAssignments =
                {
                    ("Purok 1", "Ana Dela Cruz"),
                    ("Purok 2", "Ben Villanueva")
                }
            };
            return PartialView("_Directory", vm);
        }

        // ---------- helpers ----------

        private AppointmentsIndexViewModel BuildIndex(BookAppointmentViewModel? book, RequestAssistanceViewModel? request)
        {
            book ??= new BookAppointmentViewModel();
            request ??= new RequestAssistanceViewModel();

            // Never trust the posted name/ID: always take them from the login
            book.PatientName = CurrentName;
            book.BarangayHealthId = CurrentHealthId;
            request.ResidentName = CurrentName;
            request.BarangayHealthId = CurrentHealthId;

            return new AppointmentsIndexViewModel
            {
                Book = book,
                Request = request,
                ResidentName = CurrentName,
                BarangayHealthId = CurrentHealthId,
                Services = SampleServices()   // TODO (service): load from the Services table
            };
        }

        private static List<ServiceOptionViewModel> SampleServices() => new()
        {
            new() { ServiceId = 1,  Category = "Check-Ups & Consultations", ServiceName = "General Check-Up" },
            new() { ServiceId = 2,  Category = "Check-Ups & Consultations", ServiceName = "Senior Citizen Monitoring" },
            new() { ServiceId = 3,  Category = "Maternal & Child Health",   ServiceName = "Prenatal Tracking" },
            new() { ServiceId = 4,  Category = "Maternal & Child Health",   ServiceName = "Deworming" },
            new() { ServiceId = 5,  Category = "Immunization & Vaccination", ServiceName = "Flu / Pneumonia Shot" },
            new() { ServiceId = 6,  Category = "Disease Screening",         ServiceName = "BP / Blood Sugar Monitoring" },
            new() { ServiceId = 7,  Category = "Medicine Assistance",       ServiceName = "Free Maintenance Medicines" },
            new() { ServiceId = 8,  Category = "Medicine Assistance",       ServiceName = "PhilHealth Konsulta Registration" }
        };

        // Covers every status + button combination so Merry can style them all
        private static List<MyAppointmentItemViewModel> SampleItems() => new()
        {
            new() { Id = 14, Code = "APT-2026-014", Title = "Check-Ups & Consultations: General Check-Up",
                    Date = DateTime.Today.AddDays(3), TimeOrPlace = "Morning (8:00 AM - 11:00 AM)",
                    Summary = "Mild fever and cough for 3 days", Status = "Pending", CanCancel = true },
            new() { Id = 11, Code = "APT-2026-011", Title = "Immunization & Vaccination: Flu / Pneumonia Shot",
                    Date = DateTime.Today.AddDays(7), TimeOrPlace = "Afternoon (1:00 PM - 4:00 PM)",
                    Status = "Rescheduled", CanCancel = true },
            new() { Id = 8, IsRequest = true, Code = "REQ-2026-008", Title = "Medicine Assistance: Free Maintenance Medicines",
                    Date = DateTime.Today.AddDays(1), TimeOrPlace = "Barangay Health Center",
                    Summary = "Losartan 50mg x30, Metformin 500mg x60", Status = "Ready for Pickup" },
            new() { Id = 9, Code = "APT-2026-009", Title = "Disease Screening: BP / Blood Sugar Monitoring",
                    Date = DateTime.Today.AddDays(-10), TimeOrPlace = "Morning (8:00 AM - 11:00 AM)",
                    Status = "Completed", CanDelete = true },
            new() { Id = 5, Code = "APT-2026-005", Title = "Maternal & Child Health: Deworming",
                    Date = DateTime.Today.AddDays(-20), TimeOrPlace = "Afternoon (1:00 PM - 4:00 PM)",
                    Status = "Cancelled", CanDelete = true }
        };
    }
}