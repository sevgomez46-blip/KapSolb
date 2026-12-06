using KapSolb.Data;
using KapSolb.Models;
using KapSolb.Models.Enums;
using KapSolb.Services.Interfaces;
using KapSolb.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Services
{
    public class AdminAppointmentService : IAdminAppointmentService
    {
        private readonly ApplicationDbContext _context;

        public AdminAppointmentService(ApplicationDbContext context)
        {
            _context = context;
        }

        // ===================== APPOINTMENTS =====================

        public async Task<AdminAppointmentsViewModel> GetAppointmentsPageAsync(string? search, string? status)
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            var vm = new AdminAppointmentsViewModel
            {
                Search = search,
                Status = status,
                PendingCount = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending),
                ConfirmedCount = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Confirmed),
                RescheduledCount = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Rescheduled),
                TodayCount = await _context.Appointments.CountAsync(a =>
                    a.AppointmentDate >= today && a.AppointmentDate < tomorrow
                    && a.Status != AppointmentStatus.Cancelled),
                Services = await _context.Services
                    .OrderBy(s => s.ServiceName)
                    .Select(s => s.ServiceName)
                    .ToListAsync(),
                Doctors = await _context.Doctors
                    .Where(d => d.Position == "Doctor")
                    .OrderBy(d => d.FullName)
                    .Select(d => d.FullName)
                    .ToListAsync()
            };

            var query = _context.Appointments
                .Include(a => a.Service)
                .Include(a => a.Doctor)
                .AsQueryable();

            if (Enum.TryParse<AppointmentStatus>(status, out var chosen))
            {
                query = query.Where(a => a.Status == chosen);
            }
            else
            {
                query = query.Where(a => a.Status == AppointmentStatus.Pending
                                      || a.Status == AppointmentStatus.Confirmed
                                      || a.Status == AppointmentStatus.Rescheduled);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(a => a.PatientName.Contains(s) || a.Code.Contains(s));
            }

            var rows = await query.OrderBy(a => a.AppointmentDate).ToListAsync();

            vm.Appointments = rows.Select(a => new AppointmentCardViewModel
            {
                Id = a.AppointmentId,
                Code = a.Code,
                PatientName = a.PatientName,
                ServiceName = a.Service?.ServiceName ?? "",
                DoctorName = a.Doctor?.FullName ?? "",
                Start = a.AppointmentDate,
                Status = a.Status.ToString(),
                Notes = a.Notes                      // NEW
            }).ToList();

            return vm;
        }

        public async Task<bool> ApproveAsync(int id, int adminId)
        {
            var appt = await _context.Appointments.FindAsync(id);
            if (appt == null) return false;
            if (appt.Status != AppointmentStatus.Pending && appt.Status != AppointmentStatus.Rescheduled) return false;

            appt.Status = AppointmentStatus.Confirmed;
            appt.ApprovedBy = adminId;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RescheduleAsync(int id, DateTime newSchedule, int adminId)
        {
            var appt = await _context.Appointments.FindAsync(id);
            if (appt == null) return false;
            if (appt.Status == AppointmentStatus.Completed || appt.Status == AppointmentStatus.Cancelled) return false;

            appt.AppointmentDate = newSchedule;
            appt.TimeSlot = SlotFor(newSchedule);
            appt.Status = AppointmentStatus.Rescheduled;
            appt.ApprovedBy = adminId;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> CancelAsync(int id)
        {
            var appt = await _context.Appointments.FindAsync(id);
            if (appt == null || appt.Status == AppointmentStatus.Completed) return false;

            appt.Status = AppointmentStatus.Cancelled;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> CompleteAsync(int id)
        {
            var appt = await _context.Appointments.FindAsync(id);
            if (appt == null || appt.Status != AppointmentStatus.Confirmed) return false;

            appt.Status = AppointmentStatus.Completed;
            appt.ServedAt = DateTime.Now;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<(bool Ok, string Message)> CreateAsync(NewAppointmentViewModel model, int adminId)
        {
            var service = await _context.Services.FirstOrDefaultAsync(s => s.ServiceName == model.Service);
            if (service == null) return (false, "Service not found.");

            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.FullName == model.Doctor);
            if (doctor == null) return (false, "Doctor not found.");

            // The patient must be a registered resident (e.g. "Juan Dela Cruz")
            var name = model.PatientName.Trim();
            var resident = await _context.Users
                .FirstOrDefaultAsync(u => (u.FirstName + " " + u.LastName) == name);
            if (resident == null) return (false, "Patient must be a registered resident (type first and last name).");

            var when = model.ScheduledAt!.Value;
            var duration = await _context.ClinicSettings
                .Select(c => (int?)c.DefaultAppointmentDuration)
                .FirstOrDefaultAsync() ?? 30;

            var appt = new Appointment
            {
                Code = await NextAppointmentCodeAsync(),
                UserId = resident.UserId,
                PatientName = $"{resident.FirstName} {resident.LastName}",
                ContactNo = resident.ContactNo,
                ServiceId = service.ServiceId,
                DoctorId = doctor.DoctorId,
                AppointmentDate = when,
                TimeSlot = SlotFor(when),
                DurationMinutes = duration,
                Status = AppointmentStatus.Confirmed,
                ApprovedBy = adminId,
                CreatedAt = DateTime.Now
            };

            _context.Appointments.Add(appt);
            await _context.SaveChangesAsync();
            return (true, $"Appointment {appt.Code} created.");
        }

        // ===================== ASSISTANCE REQUESTS =====================

        public async Task<List<AssistanceRequest>> GetRequestsAsync(string? status)
        {
            var query = _context.AssistanceRequests.Include(r => r.User).AsQueryable();

            if (Enum.TryParse<RequestStatus>(status, out var chosen))
            {
                query = query.Where(r => r.Status == chosen);
            }

            return await query.OrderByDescending(r => r.CreatedAt).ToListAsync();
        }

        public async Task<bool> MarkReadyAsync(int requestId, int adminId)
        {
            var req = await _context.AssistanceRequests.FindAsync(requestId);
            if (req == null || req.Status != RequestStatus.Pending) return false;

            req.Status = RequestStatus.ReadyForPickup;
            req.HandledBy = adminId;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<(bool Ok, string Message)> MarkClaimedAsync(int requestId, int adminId)
        {
            var req = await _context.AssistanceRequests.FindAsync(requestId);
            if (req == null) return (false, "Request not found.");
            if (req.Status != RequestStatus.ReadyForPickup) return (false, "Only requests that are Ready for Pickup can be claimed.");

            var items = await _context.RequestItems.Where(i => i.RequestId == requestId).ToListAsync();

            // Check all stock first so nothing changes if one medicine is short
            foreach (var item in items)
            {
                var med = await _context.Medicines.FindAsync(item.MedicineId);
                if (med == null) return (false, "A medicine in this request no longer exists.");
                if (med.Quantity < item.Quantity) return (false, $"Not enough {med.Name} in stock (have {med.Quantity}, need {item.Quantity}).");
            }

            foreach (var item in items)
            {
                var med = (await _context.Medicines.FindAsync(item.MedicineId))!;
                med.Quantity -= item.Quantity;
                med.UpdatedAt = DateTime.Now;

                _context.StockMovements.Add(new StockMovement
                {
                    MedicineId = med.MedicineId,
                    ChangeQty = -item.Quantity,
                    Reason = $"Pickup ({req.Code})",
                    AdminId = adminId,
                    CreatedAt = DateTime.Now
                });
            }

            req.Status = RequestStatus.Claimed;
            req.HandledBy = adminId;
            await _context.SaveChangesAsync();
            return (true, $"{req.Code} marked as claimed. Stock updated.");
        }

        // ===================== HELPERS =====================

        private static string SlotFor(DateTime when) =>
            when.Hour < 12 ? "Morning (8:00-11:00 AM)" : "Afternoon (1:00-5:00 PM)";

        private async Task<string> NextAppointmentCodeAsync()
        {
            var prefix = $"APT-{DateTime.Now.Year}-";
            var codes = await _context.Appointments
                .Where(a => a.Code.StartsWith(prefix))
                .Select(a => a.Code)
                .ToListAsync();

            var max = codes
                .Select(c => int.TryParse(c.Substring(prefix.Length), out var n) ? n : 0)
                .DefaultIfEmpty(0)
                .Max();

            return prefix + (max + 1).ToString("D3");
        }
    }
}