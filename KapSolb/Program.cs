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

// ---------- Admin page guard ----------
// Every admin page needs an admin login, and the admin account must still exist.
// After logout (or if the account was deleted), admin pages send you to the admin login,
// and the browser is told not to keep copies (so the Back button can't show them).
// Admin pages that don't start with /Admin go in this list.
var otherAdminPages = new[]
{
    "/Stock", "/Doctor", "/ClinicSettings", "/Statistics", "/Announcement", "/TriviaManagement"
};

app.Use(async (context, next) =>
{
    var path = context.Request.Path;
    var pathText = path.Value ?? "";

    var isAdminPage =
        (pathText.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase)
            && !path.StartsWithSegments("/AdminAccount", StringComparison.OrdinalIgnoreCase))
        || otherAdminPages.Any(p => path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase));

    if (isAdminPage)
    {
        // Written out in full because ASP.NET Core also has a class named AuthenticationService
        var result = await Microsoft.AspNetCore.Authentication.AuthenticationHttpContextExtensions
            .AuthenticateAsync(context, AuthenticationService.AdminCookie);

        var returnUrl = Uri.EscapeDataString(pathText + context.Request.QueryString);

        if (!result.Succeeded)
        {
            context.Response.Redirect("/AdminAccount/Login?returnUrl=" + returnUrl);
            return;
        }

        // The account may have been deleted while this admin was still logged in
        var idText = result.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var db = context.RequestServices.GetRequiredService<ApplicationDbContext>();
        var stillExists = int.TryParse(idText, out var adminId)
                          && await db.Admins.AnyAsync(a => a.AdminId == adminId);

        if (!stillExists)
        {
            await Microsoft.AspNetCore.Authentication.AuthenticationHttpContextExtensions
                .SignOutAsync(context, AuthenticationService.AdminCookie);
            context.Response.Redirect("/AdminAccount/Login");
            return;
        }

        context.Response.OnStarting(() =>
        {
            context.Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
            context.Response.Headers["Pragma"] = "no-cache";
            context.Response.Headers["Expires"] = "0";
            return Task.CompletedTask;
        });
    }

    await next();
});

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();