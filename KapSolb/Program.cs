using KapSolb.Data;
using KapSolb.Services;
using KapSolb.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- MVC ----------
builder.Services.AddControllersWithViews();

// ---------- Database (SQL Server + EF Core) ----------
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ---------- Login: two separate cookies, one for residents and one for admins ----------
builder.Services.AddAuthentication(AuthenticationService.UserScheme)
    .AddCookie(AuthenticationService.UserScheme, options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/Login";
        options.Cookie.Name = "KapSolb.User";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    })
    .AddCookie(AuthenticationService.AdminCookie, options =>
    {
        options.LoginPath = "/AdminAccount/Login";
        options.LogoutPath = "/AdminAccount/Logout";
        options.AccessDeniedPath = "/AdminAccount/Login";
        options.Cookie.Name = "KapSolb.Admin";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

// ---------- Services (each branch adds its own line here) ----------
builder.Services.AddScoped<IEmailSmsService, EmailSmsService>();
builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
builder.Services.AddScoped<IAdminAppointmentService, AdminAppointmentService>();
builder.Services.AddScoped<IStockService, StockService>();
builder.Services.AddScoped<IDoctorService, DoctorService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IAnnouncementService, AnnouncementService>();
builder.Services.AddScoped<IStatisticsService, StatisticsService>();   // admin-dashboard branch: remove the // once it's merged
builder.Services.AddScoped<IClinicInfoService, ClinicInfoService>();   // landing footer: reads the saved clinic contact info

var app = builder.Build();

// ---------- Create/update the database and add sample data ----------
// Works only AFTER you run Add-Migration InitialCreate.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.Migrate();
    DbInitializer.Seed(db);
    ServiceSeeder.EnsureServices(db);   // NEW: adds missing Figma services
    TriviaSeeder.EnsureQuestions(db);   // adds daily trivia questions for testing
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();   // must be BEFORE UseAuthorization
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();