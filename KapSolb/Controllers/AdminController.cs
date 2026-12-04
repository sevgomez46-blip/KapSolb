using KapSolb.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KapSolb.Controllers
{
    public class AdminController : Controller
    {
        // TEMPORARY sample data (same as the Figma). The backend will replace this with the database.
        private static readonly List<AppointmentCardViewModel> _today = new()
        {
            new() { Id = 1, Code = "APT-2026-001", PatientName = "Juan Dela Cruz",      ServiceName = "General Check-Up", DoctorName = "Dr. Cruz",
                    Start = DateTime.Today.AddHours(8),   End = DateTime.Today.AddHours(11), Status = "Pending" },
            new() { Id = 2, Code = "APT-2026-002", PatientName = "Carlo Gomez",         ServiceName = "Prenatal Care",    DoctorName = "Dr. Reyes (OB-GYN)",
                    Start = DateTime.Today.AddHours(13),  End = DateTime.Today.AddHours(17), Status = "Pending" },
            new() { Id = 3, Code = "REQ-2026-001", PatientName = "Maria Santos Santos", ServiceName = "Medicine Pickup",  DoctorName = "Losartan 50mg",
                    Start = DateTime.Today.AddHours(9.5), Status = "Confirmed" },
        };

        private static readonly List<LowStockItemViewModel> _lowStock = new()
        {
            new() { Name = "Losartan 50mg",     Quantity = 12, IsCritical = true },
            new() { Name = "Metformin 500mg",   Quantity = 40 },
            new() { Name = "Paracetamol 500mg", Quantity = 55 },
        };

        // time slot text -> (start hour, end hour)
        private static readonly Dictionary<string, (double Start, double End)> _slots = new()
        {
            ["8:00 AM - 11:00 AM"] = (8, 11),
            ["11:00 AM - 12:00 PM"] = (11, 12),
            ["1:00 PM - 5:00 PM"] = (13, 17),
        };

        private const int OtherDaysPending = 2;   // sample: pending requests on other days

        // ---------- DASHBOARD ----------
        [HttpGet]
        public IActionResult Dashboard()
        {
            var todays = _today.Where(a => a.Start.Date == DateTime.Today).OrderBy(a => a.Start).ToList();

            var model = new DashboardViewModel
            {
                TodayText = DateTime.Today.ToString("ddd, MMM d, yyyy"),
                PendingCount = OtherDaysPending + todays.Count(a => a.Status == "Pending"),
                PendingSinceYesterday = 2,
                TodayCount = 12,
                CompletedToday = 3,
                MedicinesInStock = 38,
                RunningLow = 5,
                DoctorsOnDuty = 3,
                DoctorsScheduled = 5,
                TodayAppointments = todays,
                LowStock = _lowStock,
                TimeSlots = _slots.Keys.ToList()
            };

            return View(model);
        }

        // ---------- APPROVE ----------
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Approve(int id)
        {
            var appt = _today.Find(a => a.Id == id);
            if (appt == null) return NotFound();

            appt.Status = "Confirmed";
            TempData["Success"] = $"#{appt.Code} approved.";
            return RedirectToAction(nameof(Dashboard));
        }

        // ---------- RESCHEDULE ----------
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Reschedule(int id, DateTime? newDate, string? timeSlot, string? reason)
        {
            var appt = _today.Find(a => a.Id == id);
            if (appt == null) return NotFound();

            if (newDate == null || newDate.Value.Date < DateTime.Today
                || timeSlot == null || !_slots.ContainsKey(timeSlot))
            {
                TempData["Error"] = "Choose a valid date (today or later) and a time slot.";
                return RedirectToAction(nameof(Dashboard));
            }

            var (start, end) = _slots[timeSlot];
            appt.Start = newDate.Value.Date.AddHours(start);
            appt.End = newDate.Value.Date.AddHours(end);
            appt.Status = "Rescheduled";

            TempData["Success"] = $"{appt.PatientName} moved to {appt.ScheduleText}."
                + (string.IsNullOrWhiteSpace(reason) ? "" : " Note sent to the patient.");
            return RedirectToAction(nameof(Dashboard));
        }
    }
}