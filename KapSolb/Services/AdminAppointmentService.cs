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
            var filter = NormalizeFilter(status);

            var vm = new AdminAppointmentsViewModel
            {
                Search = search,
                Status = filter,
                PendingCount = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending),
                ConfirmedCount = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Confirmed),
                RescheduledCount = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Rescheduled),
                CancelledCount = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Cancelled),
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

            if (filter == "Today")
            {
                query = query.Where(a => a.AppointmentDate >= today && a.AppointmentDate < tomorrow
                                      && a.Status != AppointmentStatus.Cancelled);
            }
            else if (filter != null)
            {
                var chosen = Enum.Parse<AppointmentStatus>(filter);
                query = query.Where(a => a.Status == chosen);
            }
            else
            {
                // Default: everything still active
                query = query.Where(a => a.Status == AppointmentStatus.Pending
                                      || a.Status == AppointmentStatus.Confirmed
                                      || a.Status == AppointmentStatus.Rescheduled);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(a => a.PatientName.Contains(s) || a.Code.Contains(s));
            }

            // Cancelled: newest first. Everything else: earliest first.
            var rows = filter == "Cancelled"
                ? await query.OrderByDescending(a => a.AppointmentDate).ToListAsync()
                : await query.OrderBy(a => a.AppointmentDate).ToListAsync();

            vm.Appointments = rows.Select(a => new AppointmentCardViewModel
            {
                Id = a.AppointmentId,
                Code = a.Code,
                PatientName = a.PatientName,
                HealthId = a.PatientBarangayHealthId ?? "",
                ContactNo = a.ContactNo,
                Category = a.Service?.Category ?? "",
                ServiceName = a.Service?.ServiceName ?? "",
                DoctorName = a.Doctor?.FullName ?? "Not assigned",
                Room = string.IsNullOrWhiteSpace(a.Doctor?.Room) ? "Not set" : a.Doctor!.Room!,
                Start = a.AppointmentDate,
                TimeSlot = a.TimeSlot,
                Notes = a.Notes ?? "",
                StatusReason = a.StatusReason ?? "",
                BookedOn = a.CreatedAt,
                Status = a.Status.ToString()
            }).ToList();

            return vm;
        }

        // Only Pending can be approved. Rescheduled already counts as approved by the clinic.
        public async Task<bool> ApproveAsync(int id, int adminId)
        {
            var appt = await _context.Appointments.FindAsync(id);
            if (appt == null || appt.Status != AppointmentStatus.Pending) return false;

            appt.Status = AppointmentStatus.Confirmed;
            appt.ApprovedBy = adminId;

            AddNotification(appt.UserId, NotificationType.Appointment,
                "Appointment confirmed",
                $"Your appointment {appt.Code} on {appt.AppointmentDate:MMM d, yyyy} ({appt.TimeSlot}) has been confirmed.",
                appt.AppointmentId);

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RescheduleAsync(int id, DateTime newSchedule, int adminId, string reason)
        {
            var appt = await _context.Appointments.FindAsync(id);
            if (appt == null) return false;
            if (appt.Status == AppointmentStatus.Completed || appt.Status == AppointmentStatus.Cancelled) return false;

            var cleanReason = CleanReason(reason);

            appt.AppointmentDate = newSchedule;
            appt.TimeSlot = SlotFor(newSchedule);
            appt.Status = AppointmentStatus.Rescheduled;   // counts as approved by the clinic
            appt.StatusReason = cleanReason;
            appt.ApprovedBy = adminId;

            AddNotification(appt.UserId, NotificationType.Appointment,
                "Appointment rescheduled",
                $"Your appointment {appt.Code} was moved to {appt.AppointmentDate:MMM d, yyyy h:mm tt} ({appt.TimeSlot}). Reason: {cleanReason}",
                appt.AppointmentId);

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> CancelAsync(int id, int adminId, string reason)
        {
            var appt = await _context.Appointments.FindAsync(id);
            if (appt == null) return false;
            if (appt.Status == AppointmentStatus.Completed || appt.Status == AppointmentStatus.Cancelled) return false;

            var cleanReason = CleanReason(reason);

            appt.Status = AppointmentStatus.Cancelled;
            appt.StatusReason = cleanReason;
            appt.ApprovedBy = adminId;

            AddNotification(appt.UserId, NotificationType.Appointment,
                "Appointment cancelled",
                $"Your appointment {appt.Code} on {appt.AppointmentDate:MMM d, yyyy} was cancelled by the health center. Reason: {cleanReason}",
                appt.AppointmentId);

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
                PatientBarangayHealthId = resident.BarangayHealthId,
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
            await _context.SaveChangesAsync();   // saved first so the appointment has its ID

            AddNotification(appt.UserId, NotificationType.Appointment,
                "Appointment confirmed",
                $"The health center booked appointment {appt.Code} for you on {appt.AppointmentDate:MMM d, yyyy} ({appt.TimeSlot}).",
                appt.AppointmentId);
            await _context.SaveChangesAsync();

            return (true, $"Appointment {appt.Code} created.");
        }

        // ===================== ASSISTANCE REQUESTS =====================

        public async Task<List<AssistanceRequest>> GetRequestsAsync(string? status)
        {
            var query = _context.AssistanceRequests
                .Include(r => r.User)
                .Include(r => r.Service)
                .AsQueryable();

            if (Enum.TryParse<RequestStatus>(status, out var chosen))
            {
                query = query.Where(r => r.Status == chosen);
            }

            return await query.OrderByDescending(r => r.CreatedAt).ToListAsync();
        }

        public async Task<AdminRequestsPageViewModel> GetRequestsPageAsync(string? status)
        {
            var requests = await GetRequestsAsync(status);
            var ids = requests.Select(r => r.RequestId).ToList();

            var items = await _context.RequestItems
                .Where(i => ids.Contains(i.RequestId))
                .ToListAsync();

            var allMedicines = await _context.Medicines.OrderBy(m => m.Name).ToListAsync();
            var byId = allMedicines.ToDictionary(m => m.MedicineId);

            var rows = requests.Select(r => new AdminRequestRowViewModel
            {
                Id = r.RequestId,
                Code = r.Code,
                PatientName = r.User == null ? "Unknown" : $"{r.User.FirstName} {r.User.LastName}",
                ServiceName = r.Service?.ServiceName ?? "",
                Details = r.Details ?? "",
                ClaimMethod = r.ClaimMethod ?? "",
                ClaimDateText = $"{r.ClaimDate:MMM d, yyyy}",
                Status = r.Status.ToString(),
                StatusText = r.Status == RequestStatus.ReadyForPickup ? "Ready for Pickup" : r.Status.ToString(),
                CreatedAt = r.CreatedAt,
                Items = items
                    .Where(i => i.RequestId == r.RequestId)
                    .Select(i => new AdminRequestItemViewModel
                    {
                        Id = i.RequestItemId,
                        MedicineName = byId.TryGetValue(i.MedicineId, out var m) ? m.Name : "Unknown medicine",
                        Quantity = i.Quantity,
                        InStock = byId.TryGetValue(i.MedicineId, out var m2) ? m2.Quantity : 0
                    }).ToList()
            }).ToList();

            return new AdminRequestsPageViewModel
            {
                Status = status,
                PendingCount = await _context.AssistanceRequests.CountAsync(r => r.Status == RequestStatus.Pending),
                ReadyCount = await _context.AssistanceRequests.CountAsync(r => r.Status == RequestStatus.ReadyForPickup),
                ClaimedCount = await _context.AssistanceRequests.CountAsync(r => r.Status == RequestStatus.Claimed),
                ClosedCount = await _context.AssistanceRequests.CountAsync(r =>
                    r.Status == RequestStatus.Rejected || r.Status == RequestStatus.Cancelled),
                Rows = rows,
                Medicines = allMedicines.Select(m => new MedicineOptionViewModel
                {
                    Id = m.MedicineId,
                    Name = m.Name,
                    Quantity = m.Quantity
                }).ToList()
            };
        }

        // Residents only type free text, so staff attach the real medicines here
        public async Task<(bool Ok, string Message)> AddRequestItemAsync(int requestId, int medicineId, int quantity)
        {
            if (quantity < 1 || quantity > 1000) return (false, "Quantity must be from 1 to 1000.");

            var req = await _context.AssistanceRequests.FindAsync(requestId);
            if (req == null) return (false, "Request not found.");
            if (!IsOpen(req.Status))
                return (false, "Medicines can only be added to pending or ready requests.");

            var med = await _context.Medicines.FindAsync(medicineId);
            if (med == null) return (false, "Medicine not found.");

            var existing = await _context.RequestItems
                .FirstOrDefaultAsync(i => i.RequestId == requestId && i.MedicineId == medicineId);

            if (existing != null)
            {
                existing.Quantity = Math.Min(1000, existing.Quantity + quantity);
            }
            else
            {
                _context.RequestItems.Add(new RequestItem
                {
                    RequestId = requestId,
                    MedicineId = medicineId,
                    Quantity = quantity
                });
            }

            await _context.SaveChangesAsync();
            return (true, $"{med.Name} x{quantity} added to {req.Code}.");
        }

        // EDIT: change the quantity of one medicine in a request
        public async Task<(bool Ok, string Message)> UpdateRequestItemAsync(int requestItemId, int quantity)
        {
            if (quantity < 1 || quantity > 1000) return (false, "Quantity must be from 1 to 1000.");

            var item = await _context.RequestItems
                .Include(i => i.Request)
                .Include(i => i.Medicine)
                .FirstOrDefaultAsync(i => i.RequestItemId == requestItemId);

            if (item == null) return (false, "Medicine item not found.");
            if (item.Request == null || !IsOpen(item.Request.Status))
                return (false, "Only pending or ready requests can be edited.");

            item.Quantity = quantity;
            await _context.SaveChangesAsync();
            return (true, $"{item.Medicine?.Name ?? "Medicine"} changed to x{quantity} for {item.Request.Code}.");
        }

        // EDIT: remove one medicine from a request
        public async Task<(bool Ok, string Message)> RemoveRequestItemAsync(int requestItemId)
        {
            var item = await _context.RequestItems
                .Include(i => i.Request)
                .Include(i => i.Medicine)
                .FirstOrDefaultAsync(i => i.RequestItemId == requestItemId);

            if (item == null) return (false, "Medicine item not found.");
            if (item.Request == null || !IsOpen(item.Request.Status))
                return (false, "Only pending or ready requests can be edited.");

            var name = item.Medicine?.Name ?? "Medicine";
            var code = item.Request.Code;

            _context.RequestItems.Remove(item);
            await _context.SaveChangesAsync();
            return (true, $"{name} removed from {code}.");
        }

        // REJECT: closes the request and tells the resident (stock was never deducted, so nothing to undo)
        public async Task<(bool Ok, string Message)> RejectRequestAsync(int requestId, int adminId, string? reason)
        {
            var req = await _context.AssistanceRequests.FindAsync(requestId);
            if (req == null) return (false, "Request not found.");
            if (!IsOpen(req.Status)) return (false, "Only pending or ready requests can be rejected.");

            req.Status = RequestStatus.Rejected;
            req.HandledBy = adminId;

            var cleanReason = string.IsNullOrWhiteSpace(reason) ? "" : reason.Trim();
            if (cleanReason.Length > 150) cleanReason = cleanReason.Substring(0, 150);
            var extra = cleanReason == "" ? "" : $" Reason: {cleanReason}";

            AddNotification(req.UserId, NotificationType.Medicine,
                "Request rejected",
                $"Your request {req.Code} was rejected.{extra}",
                req.RequestId);

            await _context.SaveChangesAsync();
            return (true, $"{req.Code} rejected. The resident was notified.");
        }

        public async Task<bool> MarkReadyAsync(int requestId, int adminId)
        {
            var req = await _context.AssistanceRequests.FindAsync(requestId);
            if (req == null || req.Status != RequestStatus.Pending) return false;

            req.Status = RequestStatus.ReadyForPickup;
            req.HandledBy = adminId;

            AddNotification(req.UserId, NotificationType.Medicine,
                "Request ready for pickup",
                $"Your request {req.Code} is ready. Show your pickup slip at the health center.",
                req.RequestId);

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

            AddNotification(req.UserId, NotificationType.Medicine,
                "Request claimed",
                $"Your request {req.Code} was marked as claimed. Thank you!",
                req.RequestId);

            await _context.SaveChangesAsync();

            return items.Count == 0
                ? (true, $"{req.Code} marked as claimed. No medicines were attached, so stock was not changed.")
                : (true, $"{req.Code} marked as claimed. Stock updated.");
        }

        // ===================== HELPERS =====================

        // "pending" -> "Pending", "today" -> "Today", anything unknown -> null (upcoming)
        private static string? NormalizeFilter(string? status)
        {
            if (string.IsNullOrWhiteSpace(status)) return null;
            if (status.Equals("Today", StringComparison.OrdinalIgnoreCase)) return "Today";

            foreach (var name in Enum.GetNames<AppointmentStatus>())
            {
                if (name.Equals(status, StringComparison.OrdinalIgnoreCase)) return name;
            }
            return null;
        }

        private static string CleanReason(string? reason)
        {
            var text = (reason ?? "").Trim();
            return text.Length > 300 ? text.Substring(0, 300) : text;
        }

        // Adds a new notification for a resident. The caller saves it together with its own change.
        private void AddNotification(int userId, NotificationType type, string title, string message, int referenceId)
        {
            _context.Notifications.Add(new Notification
            {
                UserId = userId,
                Type = type,
                Title = title,
                Message = message,
                ReferenceId = referenceId,
                IsRead = false,
                CreatedAt = DateTime.Now
            });
        }

        private static bool IsOpen(RequestStatus status) =>
            status == RequestStatus.Pending || status == RequestStatus.ReadyForPickup;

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