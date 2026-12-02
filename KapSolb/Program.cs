using KapSolb.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- MVC ----------
builder.Services.AddControllersWithViews();

// ---------- Database (SQL Server + EF Core) ----------
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ---------- Login: two separate cookies, one for residents and one for admins ----------
// Resident controllers use:  [Authorize(AuthenticationSchemes = "UserCookie")]
// Admin controllers use:     [Authorize(AuthenticationSchemes = "AdminCookie")]
builder.Services.AddAuthentication("UserCookie")
    .AddCookie("UserCookie", options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/Login";
        options.Cookie.Name = "KapSolb.User";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    })
    .AddCookie("AdminCookie", options =>
    {
        options.LoginPath = "/AdminAccount/Login";
        options.LogoutPath = "/AdminAccount/Logout";
        options.AccessDeniedPath = "/AdminAccount/Login";
        options.Cookie.Name = "KapSolb.Admin";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

// ---------- Services (each branch adds its own line here) ----------
// builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();   // Gomez
// builder.Services.AddScoped<IStockService, StockService>();                     // Lucernas

var app = builder.Build();

// ---------- Create/update the database and add sample data ----------
// Turn this on ONLY AFTER running Add-Migration InitialCreate.
// using (var scope = app.Services.CreateScope())
// {
//     var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
//     db.Database.Migrate();
//     DbInitializer.Seed(db);
// }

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