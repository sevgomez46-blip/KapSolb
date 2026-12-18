# KapSolb

**Got a health question? KapSolb has the solution!**

KapSolb is a web app for barangay health centers. Residents can check which doctors are on duty, book appointments, request medicine, and use simple health tools from their phone or computer. Health center staff manage appointments, doctors, stock, and announcements in one admin panel.

**Live site:** https://kapsolb-egbrdsa3d3dbcpfw.malaysiawest-01.azurewebsites.net

---

## Features

### Resident side
- Sign up and log in, with a personal profile and profile photo
- Book appointments for yourself or a family member
- View, cancel, and track appointment status, and accept rescheduled appointments
- Request medicine or prescriptions, with a pickup time slot
- BMI calculator
- Daily calorie intake calculator based on a weight goal
- Daily BarangayCare trivia questions
- See which doctors are on duty today
- Healthcare updates and announcements
- Notifications and reminders for appointments and pickups
- Clinic directory and emergency contact numbers

### Admin side
- Separate admin login
- Manage appointments: approve, reschedule, or decline with a reason; mark as completed or not claimed
- Manage medicine and prescription requests
- Manage medicine stock
- Manage doctors, duty days, and leave status
- Post healthcare updates and announcements
- Manage trivia questions
- Statistics dashboard
- Clinic settings (contact and emergency numbers)

---

## Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core MVC (.NET 10) |
| Language | C# |
| Database | SQL Server (LocalDB for development, Azure SQL Database for production) |
| ORM | Entity Framework Core 10 (Code-First migrations) |
| Authentication | Cookie authentication (separate resident and admin logins) |
| Frontend | Razor Views, HTML, CSS, JavaScript |
| Hosting | Microsoft Azure App Service (Azure for Students) |

---

## Getting Started (Local)

### Requirements
- Visual Studio 2026 (or newer) with the **ASP.NET and web development** workload
- .NET 10 SDK
- SQL Server LocalDB (included with Visual Studio)

### Steps
1. Clone the repository:
   ```
   git clone <repository-url>
   ```
2. Open the `.sln` file in Visual Studio.
3. Set up the email settings with **User Secrets** (right-click the project → **Manage User Secrets**):
   ```json
   {
     "Email": {
       "SmtpHost": "smtp.gmail.com",
       "SmtpPort": "587",
       "Username": "your-email@gmail.com",
       "Password": "your-app-password",
       "From": "your-email@gmail.com"
     }
   }
   ```
   Never commit real passwords to the repository.
4. Create the database. Open **Tools → NuGet Package Manager → Package Manager Console** and run:
   ```
   Update-Database
   ```
   The app also applies migrations and adds sample data automatically when it starts.
5. Press **F5** to run.

---

## Deployment

KapSolb is deployed to **Microsoft Azure** using:
- **Azure App Service** (Windows, self-contained .NET 10 publish)
- **Azure SQL Database**

The production connection string and email settings are stored in the App Service **Environment variables**, not in the code. To deploy an update, use **Publish** in Visual Studio with the saved Web Deploy profile.

---

## Project Structure

```
KapSolb/
├── Controllers/     # Resident and admin controllers
├── Data/            # ApplicationDbContext and seeders
├── Migrations/      # EF Core Code-First migrations
├── Models/          # Database entities and enums
├── Services/        # Business logic (appointments, notifications, email, etc.)
├── ViewModels/      # Data passed to the views
├── Views/           # Razor pages
├── wwwroot/         # CSS, JavaScript, images, fonts
└── Program.cs       # App setup, authentication, startup
```

---

## Team

| Member | Role |
|---|---|
| Josevero Gomez | Scrum Master, Resident Backend |
| Merry Magdaline Reodique | Resident Frontend |
| Lucernas | Admin Backend |
| Trayfalgar | Admin Frontend |

---

## Security Notes
- Residents can only view and change their own records.
- Residents and admins use separate login cookies.
- Passwords, API keys, and connection strings are kept in User Secrets (local) and Azure Environment variables (production), never in the repository.
