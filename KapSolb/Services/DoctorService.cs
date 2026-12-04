using System.Globalization;
using KapSolb.Data;
using KapSolb.Models;
using KapSolb.Services.Interfaces;
using KapSolb.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Services
{
    public class DoctorService : IDoctorService
    {
        private readonly ApplicationDbContext _context;

        private static readonly List<string> AllDays = new() { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };

        // Clinic hours: schedules must stay inside 8:00 AM - 5:00 PM
        private static readonly TimeSpan ClinicOpen = new(8, 0, 0);
        private static readonly TimeSpan ClinicClose = new(17, 0, 0);

        private const string HoursError = "Hours must be within clinic hours, 8:00 AM - 5:00 PM (e.g. 9:00 AM - 3:00 PM).";

        public DoctorService(ApplicationDbContext context)
        {
            _context = context;
        }

        // ---------- PAGE ----------
        public async Task<DoctorsViewModel> GetPageAsync(string? dept, DoctorFormViewModel form)
        {
            var doctors = await _context.Doctors
                .Include(d => d.Department)
                .OrderBy(d => d.FullName)
                .ToListAsync();

            var cards = doctors.Select(ToCard).ToList();

            IEnumerable<DoctorCardViewModel> list = cards;
            if (!string.IsNullOrWhiteSpace(dept))
            {
                list = list.Where(c => c.Department == dept);
            }

            return new DoctorsViewModel
            {
                Doctors = list.ToList(),
                Departments = await _context.Departments.OrderBy(d => d.Name).Select(d => d.Name).ToListAsync(),
                Department = dept,
                OnDutyCount = cards.Count(c => c.IsAvailable),
                TodayText = DateTime.Today.ToString("MMM d, yyyy"),
                NewDoctor = form
            };
        }

        // ---------- ADD DOCTOR ----------
        // Returns field -> error message (empty = valid)
        public async Task<Dictionary<string, string>> ValidateNewDoctorAsync(DoctorFormViewModel model)
        {
            var errors = new Dictionary<string, string>();

            if (!await _context.Departments.AnyAsync(d => d.Name == model.Department))
                errors["Department"] = "Choose a department.";

            var name = (model.FullName ?? string.Empty).Trim().ToLower();
            if (name.Length > 0 && await _context.Doctors.AnyAsync(d => d.FullName.ToLower() == name))
                errors["FullName"] = "This doctor is already in the list.";

            if (!string.IsNullOrWhiteSpace(model.Hours) && !TryParseHours(model.Hours, out _, out _))
                errors["Hours"] = HoursError;

            return errors;
        }

        public async Task<string> CreateAsync(DoctorFormViewModel model)
        {
            var department = await _context.Departments.FirstAsync(d => d.Name == model.Department);
            TryParseHours(model.Hours, out var start, out var end);

            var doctor = new Doctor
            {
                FullName = model.FullName.Trim(),
                Position = "Doctor",
                DepartmentId = department.DepartmentId,
                Room = null,                          // assign later
                DutyDays = "Mon,Tue,Wed,Thu,Fri",
                StartTime = start,
                EndTime = end,
                IsAvailable = model.IsAvailable
            };

            _context.Doctors.Add(doctor);
            await _context.SaveChangesAsync();
            return $"{doctor.FullName} was added.";
        }

        // ---------- EDIT SCHEDULE ----------
        public async Task<(bool Ok, string Message)> SaveScheduleAsync(EditScheduleViewModel model)
        {
            var doctor = await _context.Doctors.FindAsync(model.Id);
            if (doctor == null) return (false, "Doctor not found.");

            var days = (model.Days ?? new List<string>()).Where(AllDays.Contains).ToList();
            if (days.Count == 0 || string.IsNullOrWhiteSpace(model.Hours))
                return (false, "Pick at least one working day and enter the hours.");

            if (!TryParseHours(model.Hours, out var start, out var end))
                return (false, HoursError);

            doctor.DutyDays = string.Join(",", AllDays.Where(days.Contains));
            doctor.StartTime = start;
            doctor.EndTime = end;
            await _context.SaveChangesAsync();
            return (true, $"{doctor.FullName}'s schedule was updated.");
        }

        // ---------- AVAILABLE / UNAVAILABLE ----------
        public async Task<(bool Ok, string Message)> ToggleAsync(int id)
        {
            var doctor = await _context.Doctors.FindAsync(id);
            if (doctor == null) return (false, "Doctor not found.");

            doctor.IsAvailable = !doctor.IsAvailable;
            if (doctor.IsAvailable) doctor.OnLeaveUntil = null;

            await _context.SaveChangesAsync();
            return (true, doctor.IsAvailable
                ? $"{doctor.FullName} is now available."
                : $"{doctor.FullName} is now unavailable.");
        }

        // ---------- DELETE ----------
        public async Task<(bool Ok, string Message)> DeleteAsync(int id)
        {
            var doctor = await _context.Doctors.FindAsync(id);
            if (doctor == null) return (false, "Doctor not found.");

            if (await _context.Appointments.AnyAsync(a => a.DoctorId == id))
                return (false, $"{doctor.FullName} has appointments and can't be deleted. Mark them unavailable instead.");

            _context.Doctors.Remove(doctor);
            await _context.SaveChangesAsync();
            return (true, $"{doctor.FullName} was deleted.");
        }

        // ================= HELPERS =================

        // Database Doctor -> card on the page
        private static DoctorCardViewModel ToCard(Doctor d)
        {
            var deptName = d.Department?.Name ?? "";
            return new DoctorCardViewModel
            {
                Id = d.DoctorId,
                Name = d.FullName,
                Specialty = d.Position == "Doctor" ? (deptName == "" ? "Doctor" : deptName) : d.Position,
                Department = deptName,
                Room = d.Room ?? (d.AssignedPurok ?? "No room yet"),
                Days = ParseDays(d.DutyDays),
                Hours = $"{FormatTime(d.StartTime)} - {FormatTime(d.EndTime)}",
                IsAvailable = d.IsAvailable,
                Note = !d.IsAvailable && d.OnLeaveUntil.HasValue
                    ? $"On leave until {d.OnLeaveUntil.Value:MMM d}"
                    : null
            };
        }

        // "Mon-Fri" or "Mon,Tue,Wed" -> ["Mon","Tue","Wed",...]
        private static List<string> ParseDays(string? dutyDays)
        {
            if (string.IsNullOrWhiteSpace(dutyDays)) return new List<string>();

            var text = dutyDays.Replace(" ", "");
            if (text.Contains('-') && !text.Contains(','))
            {
                var parts = text.Split('-');
                var from = AllDays.IndexOf(parts[0]);
                var to = AllDays.IndexOf(parts[1]);
                if (from >= 0 && to >= from) return AllDays.GetRange(from, to - from + 1);
            }

            return text.Split(',').Where(AllDays.Contains).ToList();
        }

        // "8:00 AM - 5:00 PM" -> 08:00 and 17:00 (must be inside clinic hours)
        private static bool TryParseHours(string hours, out TimeSpan start, out TimeSpan end)
        {
            start = end = TimeSpan.Zero;
            var parts = hours.Replace("–", "-").Split('-', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2) return false;

            if (!DateTime.TryParse(parts[0], CultureInfo.InvariantCulture, DateTimeStyles.None, out var s)) return false;
            if (!DateTime.TryParse(parts[1], CultureInfo.InvariantCulture, DateTimeStyles.None, out var e)) return false;

            start = s.TimeOfDay;
            end = e.TimeOfDay;

            return start >= ClinicOpen
                && end <= ClinicClose
                && end > start;
        }

        // 13:00 -> "1:00 PM" (empty if no time set)
        private static string FormatTime(TimeSpan? time) =>
            time.HasValue
                ? DateTime.Today.Add(time.Value).ToString("h:mm tt", CultureInfo.InvariantCulture)
                : "";
    }
}