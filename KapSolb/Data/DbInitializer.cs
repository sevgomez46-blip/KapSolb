using KapSolb.Models;
using KapSolb.Models.Enums;
using Microsoft.AspNetCore.Identity;

namespace KapSolb.Data;

public static class DbInitializer
{
    public static void Seed(ApplicationDbContext context)
    {
        if (context.Admins.Any()) return;   // already has data, skip

        // ---------- Admins (test password: Admin@123) ----------
        var hasher = new PasswordHasher<Admin>();

        var liza = new Admin
        {
            IdNumber = "87654321",
            FirstName = "Liza",
            MiddleName = "Ramos",
            LastName = "Fernandez",
            Email = "liza.fernandez@kapsolb.ph",
            ContactNo = "09171112222",
            Role = AdminRole.SuperAdmin
        };
        liza.PasswordHash = hasher.HashPassword(liza, "Admin@123");

        var marie = new Admin
        {
            IdNumber = "87654322",
            FirstName = "Marie",
            MiddleName = "Gonzales",
            LastName = "Villanueva",
            Email = "marie.villanueva@kapsolb.ph",
            ContactNo = "09183334444",
            Role = AdminRole.Nurse
        };
        marie.PasswordHash = hasher.HashPassword(marie, "Admin@123");

        context.Admins.AddRange(liza, marie);

        // ---------- Departments ----------
        var genMed = new Department { Name = "General Medicine" };
        var obgyn = new Department { Name = "OB-GYN" };
        var peds = new Department { Name = "Pediatrics" };
        context.Departments.AddRange(genMed, obgyn, peds);

        // ---------- Services ----------
        context.Services.AddRange(
            new Service { Category = "Check-Ups & Consultations", ServiceName = "General check-up", Department = genMed },
            new Service { Category = "Maternal & Child Health", ServiceName = "Prenatal tracking", Department = obgyn },
            new Service { Category = "Vaccination & Immunization", ServiceName = "Child vaccination", Department = peds },
            new Service { Category = "Medicine & Assistance", ServiceName = "Free maintenance medicines", Department = genMed });

        // ---------- Doctors ----------
        context.Doctors.AddRange(
            new Doctor
            {
                FullName = "Dr. Cruz",
                Position = "Doctor",
                Department = genMed,
                Room = "Room 1",
                StartTime = new TimeSpan(8, 0, 0),
                EndTime = new TimeSpan(17, 0, 0)
            },
            new Doctor
            {
                FullName = "Dr. Reyes",
                Position = "Doctor",
                Department = obgyn,
                Room = "Room 2",
                StartTime = new TimeSpan(13, 0, 0),
                EndTime = new TimeSpan(17, 0, 0)
            },
            new Doctor
            {
                FullName = "Elena Cruz",
                Position = "BHW",
                DutyDays = "Mon,Tue,Wed,Thu,Fri,Sat",
                StartTime = new TimeSpan(8, 0, 0),
                EndTime = new TimeSpan(17, 0, 0),
                AssignedPurok = "Purok 1 & 2"
            });

        // ---------- Medicines ----------
        context.Medicines.AddRange(
            new Medicine { Name = "Losartan 50mg", Category = "Maintenance", Quantity = 12, ExpiryDate = new DateTime(2027, 12, 31) },
            new Medicine { Name = "Metformin 500mg", Category = "Maintenance", Quantity = 40, ExpiryDate = new DateTime(2027, 6, 30) },
            new Medicine { Name = "Paracetamol 500mg", Category = "Fever & Pain", Quantity = 55, ExpiryDate = new DateTime(2027, 3, 15) });

        // ---------- Announcements ----------
        context.Announcements.AddRange(
            new Announcement
            {
                Title = "Free Flu & Booster Drive",
                Type = "Advisory",
                Message = "Free flu and booster shots for all residents.",
                Schedule = "Every Saturday, 8:00 AM - 12:00 PM",
                Location = "Barangay Health Center",
                SendSms = true,
                PostedByAdmin = liza
            },
            new Announcement
            {
                Title = "Dengue Prevention",
                Type = "Health Advisory",
                Message = "Keep surroundings dry and get free prevention kits.",
                Schedule = "Every Wednesday, 12:00 PM - 5:00 PM",
                Location = "Barangay Hall",
                SendSms = true,
                PostedByAdmin = liza
            });

        // ---------- Clinic settings (one row) ----------
        context.ClinicSettings.Add(new ClinicSetting
        {
            ContactEmail = "healthcenter@kapsolb.ph",
            Address = "Purok 3, Sampaloc, Manila"
        });

        context.SaveChanges();
    }
}