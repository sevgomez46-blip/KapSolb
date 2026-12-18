using KapSolb.Models;
using Microsoft.EntityFrameworkCore;

namespace KapSolb.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    // ---------- Admin side (Lucernas) ----------
    public DbSet<Admin> Admins { get; set; }
    public DbSet<Department> Departments { get; set; }
    public DbSet<Service> Services { get; set; }
    public DbSet<Doctor> Doctors { get; set; }
    public DbSet<Medicine> Medicines { get; set; }
    public DbSet<StockMovement> StockMovements { get; set; }
    public DbSet<Announcement> Announcements { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<ClinicSetting> ClinicSettings { get; set; }

    // ---------- Resident side (Gomez) ----------
    public DbSet<User> Users { get; set; }
    public DbSet<PasswordReset> PasswordResets { get; set; }
    public DbSet<BmiRecord> BmiRecords { get; set; }
    public DbSet<CalorieRecord> CalorieRecords { get; set; }
    public DbSet<TriviaQuestion> TriviaQuestions { get; set; }
    public DbSet<TriviaScore> TriviaScores { get; set; }
    public DbSet<Appointment> Appointments { get; set; }
    public DbSet<AssistanceRequest> AssistanceRequests { get; set; }
    public DbSet<RequestItem> RequestItems { get; set; }

    // ---------- FE-16: Daily Trivia Attempt ----------
    public DbSet<TriviaDailyAttempt> TriviaDailyAttempts { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Admin>().HasIndex(a => a.IdNumber).IsUnique();
        modelBuilder.Entity<Admin>().HasIndex(a => a.Email).IsUnique();

        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<User>().HasIndex(u => u.BarangayHealthId).IsUnique();
        modelBuilder.Entity<Appointment>().HasIndex(a => a.Code).IsUnique();
        modelBuilder.Entity<AssistanceRequest>().HasIndex(r => r.Code).IsUnique();

        // FE-16: Only one trivia attempt per user per day
        modelBuilder.Entity<TriviaDailyAttempt>(entity =>
        {
            entity.HasKey(a => new { a.UserId, a.PlayDay });

            entity.Property(a => a.PlayDay)
                .HasColumnType("date");

            entity.Property(a => a.RowVersion)
                .IsRowVersion();

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}