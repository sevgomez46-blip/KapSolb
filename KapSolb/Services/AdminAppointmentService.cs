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
        private readonly IEmailSmsService _email;

        public AdminAppointmentService(ApplicationDbContext context, IEmailSmsService email)
        {
            _context = context;
            _email = email;
        }

        // ===================== APPOINTMENTS =====================

        public async Task<AdminAppointmentsViewModel> GetAppointmentsPageAsync(string? search, string? status)
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);
            var filter = NormalizeFilter(status);

            // Same services as the resident booking (no Medicine & Assistance)
            var services = await _context.Services
                .Where(s => s.Category != ServiceSeeder.AssistanceCategory)
                .OrderBy(s => s.Category)
                .ThenBy(s => s.ServiceName)
                .Select(s => new ServiceOptionViewModel
                {
                    ServiceId = s.ServiceId,
                    Category = s.Category,
                    ServiceName = s.ServiceName
                })
                .ToListAsync();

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

                ServiceOptions = services,
                Categories = services.Select(s => s.Category).Distinct().ToList(),
                Doctors = await _context.Doctors
                    .Where(d => d.Position == "Doctor")
                    .OrderBy(d => d.FullName)
                    .Select(d => new DoctorOptionViewModel
                    {
                        Id = d.DoctorId,
                        Name = d.FullName,
                        Room = d.Room ?? ""
                    })
                    .ToListAsync(),
                TimeSlots = ClinicSlots.All.ToList()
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

            var rows = await query.ToListAsync();

            // Sort by day, then Morning before Afternoon. Cancelled: newest first.
            rows = filter == "Cancelled"
                ? rows.OrderByDescending(a => a.AppointmentDate.Date)
                      .ThenByDescending(a => ClinicSlots.Rank(a.TimeSlot)).ToList()
                : rows.OrderBy(a => a.AppointmentDate.Date)
                      .ThenBy(a => ClinicSlots.Rank(a.TimeSlot))
                      .ThenBy(a => a.AppointmentDate).ToList();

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

        public async Task<bool> RescheduleAsync(int id, DateTime newDate, string timeSlot, int adminId, string reason)
        {
            var appt = await _context.Appointments.FindAsync(id);
            if (appt == null) return false;
            if (appt.Status == AppointmentStatus.Completed || appt.Status == AppointmentStatus.Cancelled) return false;
            if (!ClinicSlots.IsValid(timeSlot) || !ClinicSlots.IsStillOpen(newDate, timeSlot)) return false;

            var cleanReason = CleanReason(reason);

            appt.AppointmentDate = newDate.Date.Add(ClinicSlots.StartOf(timeSlot));
            appt.TimeSlot = timeSlot;
            appt.Status = AppointmentStatus.Rescheduled;   // counts as approved by the clinic
            appt.StatusReason = cleanReason;
            appt.ApprovedBy = adminId;

            AddNotification(appt.UserId, NotificationType.Appointment,
                "Appointment rescheduled",
                $"Your appointment {appt.Code} was moved to {appt.AppointmentDate:MMM d, yyyy}, {appt.TimeSlot}. Reason: {cleanReason}",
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
            AddNotification(appt.UserId, NotificationType.Appointment,
                "Appointment completed",
                $"Your appointment {appt.Code} has been completed. Thank you for visiting your barangay health center.",
                appt.AppointmentId);
            await _context.SaveChangesAsync();
            return true;
        }

        // Admin booking: same fields as the resident booking, but confirmed right away
        public async Task<(bool Ok, string Message)> CreateAsync(NewAppointmentViewModel model, int adminId)
        {
            var service = await _context.Services.FirstOrDefaultAsync(s => s.ServiceId == model.ServiceId);
            if (service == null || service.Category == ServiceSeeder.AssistanceCategory)
                return (false, "Choose a valid service.");
            if (service.Category != model.Category)
                return (false, "The service doesn't match the chosen category.");

            if (!ClinicSlots.IsValid(model.TimeSlot))
                return (false, "Choose a valid time slot.");

            if (!model.Date.HasValue)
                return (false, "Choose a valid appointment date.");
            var day = model.Date.Value.Date;
            if (!ClinicSlots.IsStillOpen(day, model.TimeSlot))
                return (false, "That time slot has already passed. Pick a later slot or another day.");

            Doctor? doctor = null;
            if (model.DoctorId.HasValue)
            {
                doctor = await _context.Doctors.FindAsync(model.DoctorId.Value);
                if (doctor == null) return (false, "Doctor not found.");
            }

            // The Barangay Health ID links the appointment to a resident account
            var healthId = model.BarangayHealthId.Trim();
            var resident = await _context.Users.FirstOrDefaultAsync(u => u.BarangayHealthId == healthId);
            if (resident == null)
                return (false, "No registered resident has that Barangay Health ID.");

            // Same rule as the resident booking: one active booking per service, day and slot
            var nextDay = day.AddDays(1);
            var alreadyBooked = await _context.Appointments.AnyAsync(a =>
                a.UserId == resident.UserId &&
                a.ServiceId == service.ServiceId &&
                a.AppointmentDate >= day && a.AppointmentDate < nextDay &&
                a.TimeSlot == model.TimeSlot &&
                (a.Status == AppointmentStatus.Pending ||
                 a.Status == AppointmentStatus.Confirmed ||
                 a.Status == AppointmentStatus.Rescheduled));
            if (alreadyBooked)
                return (false, "This resident already has this service booked for that slot.");

            var duration = await _context.ClinicSettings
                .Select(c => (int?)c.DefaultAppointmentDuration)
                .FirstOrDefaultAsync() ?? 30;

            var appt = new Appointment
            {
                Code = Guid.NewGuid().ToString("N").Substring(0, 20),   // temporary, replaced below
                UserId = resident.UserId,
                PatientName = model.PatientName.Trim(),
                PatientBarangayHealthId = healthId,
                ContactNo = resident.ContactNo,
                ServiceId = service.ServiceId,
                DoctorId = doctor?.DoctorId,
                AppointmentDate = day.Add(ClinicSlots.StartOf(model.TimeSlot)),
                TimeSlot = model.TimeSlot,
                DurationMinutes = duration,
                Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim(),
                Status = AppointmentStatus.Confirmed,
                ApprovedBy = adminId,
                CreatedAt = DateTime.Now
            };

            _context.Appointments.Add(appt);
            await _context.SaveChangesAsync();   // saved first so the appointment has its ID

            // Same code format as the resident booking
            appt.Code = $"APT-{DateTime.Now.Year}-{appt.AppointmentId:D3}";

            AddNotification(appt.UserId, NotificationType.Appointment,
                "Appointment confirmed",
                $"The health center booked appointment {appt.Code} for {appt.PatientName} on {appt.AppointmentDate:MMM d, yyyy} ({appt.TimeSlot}).",
                appt.AppointmentId);
            await _context.SaveChangesAsync();

            // Optional confirmation email to the resident account
            var emailNote = "";
            if (model.SendEmail)
            {
                if (string.IsNullOrWhiteSpace(resident.Email))
                {
                    emailNote = " No email was sent because the resident has no email address.";
                }
                else
                {
                    var subject = $"KapSolb appointment confirmed - {appt.Code}";
                    var body =
                        $"Hello {resident.FirstName},\n\n" +
                        $"The Barangay Health Center booked an appointment for {appt.PatientName}.\n\n" +
                        $"Reference: {appt.Code}\n" +
                        $"Service: {service.Category} - {service.ServiceName}\n" +
                        $"Date: {appt.AppointmentDate:dddd, MMMM d, yyyy}\n" +
                        $"Time: {appt.TimeSlot}\n" +
                        (doctor == null ? "" : $"Doctor: {doctor.FullName}{(string.IsNullOrWhiteSpace(doctor.Room) ? "" : " (" + doctor.Room + ")")}\n") +
                        "\nPlease bring your Barangay Health ID. If you can't come, you can cancel it in your KapSolb account.\n\n" +
                        "KapSolb Barangay Health Center";

                    try
                    {
                        await _email.SendEmailAsync(resident.Email, subject, body);
                        emailNote = $" A confirmation email was sent to {resident.Email}.";
                    }
                    catch
                    {
                        emailNote = " The appointment was saved, but the email could not be sent.";
                    }
                }
            }

            return (true, $"Appointment {appt.Code} created.{emailNote}");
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

        public async Task<AdminRequestsPageViewModel> GetRequestsPageAsync(string? status, string? type)
        {
            // Request types = the "Medicine & Assistance" services
            var types = await _context.Services
                .Where(s => s.Category == ServiceSeeder.AssistanceCategory)
                .OrderBy(s => s.ServiceId)
                .Select(s => s.ServiceName)
                .ToListAsync();

            if (string.IsNullOrWhiteSpace(type) || !types.Contains(type)) type = null;

            var requests = await GetRequestsAsync(status);
            if (type != null)
            {
                requests = requests.Where(r => r.Service?.ServiceName == type).ToList();
            }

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
                IsMedicine = IsMedicineRequest(r.Service?.ServiceName),
                Details = r.Details ?? "",
                ClaimMethod = r.ClaimMethod ?? "",
                ClaimDateText = $"{r.ClaimDate:MMM d, yyyy}",
                Status = r.Status.ToString(),
                StatusText = RequestStatusText(r.Status),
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
                Type = type,
                Types = types,
                PendingCount = await _context.AssistanceRequests.CountAsync(r => r.Status == RequestStatus.Pending),
                ReadyCount = await _context.AssistanceRequests.CountAsync(r => r.Status == RequestStatus.ReadyForPickup),
                ClaimedCount = await _context.AssistanceRequests.CountAsync(r => r.Status == RequestStatus.Claimed),
                ClosedCount = await _context.AssistanceRequests.CountAsync(r =>
                    r.Status == RequestStatus.Rejected || r.Status == RequestStatus.Cancelled
                    || r.Status == RequestStatus.NotClaimed),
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

            var req = await _context.AssistanceRequests
                .Include(r => r.Service)
                .FirstOrDefaultAsync(r => r.RequestId == requestId);
            if (req == null) return (false, "Request not found.");
            if (!IsMedicineRequest(req.Service?.ServiceName))
                return (false, "Medicines can only be added to medicine requests.");
            if (!IsOpen(req.Status))
                return (false, "Medicines can only be added to pending or ready requests.");

            var med = await _context.Medicines.FindAsync(medicineId);
            if (med == null) return (false, "Medicine not found.");

            var existing = await _context.RequestItems
                .FirstOrDefaultAsync(i => i.RequestId == requestId && i.MedicineId == medicineId);

            // Can't give more than what's in stock
            var total = (existing?.Quantity ?? 0) + quantity;
            if (total > med.Quantity)
                return (false, $"Invalid quantity: only {med.Quantity} {med.Unit} of {med.Name} in stock (low stock).");
            if (total > 1000)
                return (false, "Quantity must be from 1 to 1000.");

            if (existing != null)
            {
                existing.Quantity = total;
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

            // Can't give more than what's in stock
            if (item.Medicine != null && quantity > item.Medicine.Quantity)
                return (false, $"Invalid quantity: only {item.Medicine.Quantity} {item.Medicine.Unit} of {item.Medicine.Name} in stock (low stock).");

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

        // REJECT: only for Pending requests (Ready ones use "Not Claimed"). Stock was never deducted.
        public async Task<(bool Ok, string Message)> RejectRequestAsync(int requestId, int adminId, string? reason)
        {
            var req = await _context.AssistanceRequests.FindAsync(requestId);
            if (req == null) return (false, "Request not found.");
            if (req.Status != RequestStatus.Pending) return (false, "Only pending requests can be rejected.");

            req.Status = RequestStatus.Rejected;
            req.HandledBy = adminId;

            var extra = ReasonText(reason);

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

            var pickupTime = string.IsNullOrWhiteSpace(req.PickupTimeSlot)
                ? (req.PickupTime ?? "Not specified") : req.PickupTimeSlot;
            AddNotification(req.UserId, NotificationType.Medicine,
                "Request ready for pickup",
                $"Your request {req.Code} is ready. Preferred pickup: {req.ClaimDate:MMM d, yyyy}, {pickupTime}. Confirm the schedule with the health center. Bring your Barangay Health ID and request reference.",
                req.RequestId);

            await _context.SaveChangesAsync();
            return true;
        }

        // CLAIMED: takes the medicines out of stock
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

        // NOT CLAIMED: the resident never picked it up. Closes the request; stock does NOT change.
        public async Task<(bool Ok, string Message)> MarkNotClaimedAsync(int requestId, int adminId, string? reason)
        {
            var req = await _context.AssistanceRequests.FindAsync(requestId);
            if (req == null) return (false, "Request not found.");
            if (req.Status != RequestStatus.ReadyForPickup)
                return (false, "Only requests that are Ready for Pickup can be marked Not Claimed.");

            req.Status = RequestStatus.NotClaimed;
            req.HandledBy = adminId;

            var extra = ReasonText(reason);

            AddNotification(req.UserId, NotificationType.Medicine,
                "Request not claimed",
                $"Your request {req.Code} was not claimed and has been closed. Please submit a new request if you still need it.{extra}",
                req.RequestId);

            await _context.SaveChangesAsync();
            return (true, $"{req.Code} marked as Not Claimed. Stock was not changed.");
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

        // Optional reason for requests (max 150 characters)
        private static string ReasonText(string? reason)
        {
            var text = string.IsNullOrWhiteSpace(reason) ? "" : reason.Trim();
            if (text.Length > 150) text = text.Substring(0, 150);
            return text == "" ? "" : $" Reason: {text}";
        }

        // Only medicine requests use stock (e.g., "Free Maintenance Medicines")
        private static bool IsMedicineRequest(string? serviceName) =>
            serviceName != null && serviceName.Contains("Medicine", StringComparison.OrdinalIgnoreCase);

        private static string RequestStatusText(RequestStatus status) => status switch
        {
            RequestStatus.ReadyForPickup => "Ready for Pickup",
            RequestStatus.NotClaimed => "Not Claimed",
            _ => status.ToString()
        };

        // Adds a new notification for a resident. The caller saves it together with its own change.
        private void AddNotification(int userId, NotificationType type, string title, string message, int referenceId)
        {
            _context.Notifications.Add(new Notification
            {
                UserId = userId,
                Type = type,
                Title = title.Length > 100 ? title.Substring(0, 97) + "..." : title,
                Message = message.Length > 300 ? message.Substring(0, 297) + "..." : message,
                ReferenceId = referenceId,
                IsRead = false,
                CreatedAt = DateTime.UtcNow.AddHours(8)
            });
        }

        private static bool IsOpen(RequestStatus status) =>
            status == RequestStatus.Pending || status == RequestStatus.ReadyForPickup;
    }
}