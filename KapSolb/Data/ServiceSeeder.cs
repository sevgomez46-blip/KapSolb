using KapSolb.Models;

namespace KapSolb.Data
{
    public static class ServiceSeeder
    {
        public const string AssistanceCategory =
            "Medicine & Assistance";

        public static void EnsureServices(
            ApplicationDbContext context)
        {
            var services = context.Services.ToList();

            // FE-17: Retain Infant / Child Vaccine.
            RenameExistingService(
                services,
                "Vaccination & Immunization",
                "Infant / Child Vaccine",
                "Child Vaccination",
                "Child Vaccine",
                "Infant / Child Vaccination"
            );

            // FE-18: Rename Dengue service.
            RenameExistingService(
                services,
                "Disease Screening",
                "Dengue Seasonal Disease",
                "Dengue / Seasonal Diseases",
                "Dengue / Seasonal Disease",
                "Dengue Seasonal Diseases",
                "Dengue"
            );

            var wanted = new List<(string Category, string Name)>
            {
                ("Check-Ups & Consultations", "General Check-Up"),
                ("Check-Ups & Consultations", "Prenatal Care"),
                ("Check-Ups & Consultations", "Senior Citizen Monitoring"),
                ("Check-Ups & Consultations", "Dental Schedule"),

                ("Maternal & Child Health", "Prenatal Tracking"),
                ("Maternal & Child Health", "Family Planning Counseling"),
                ("Maternal & Child Health", "Nutrition Program (Operation Timbang)"),
                ("Maternal & Child Health", "Deworming"),

                ("Vaccination & Immunization", "Infant / Child Vaccine"),
                ("Vaccination & Immunization", "Booster Shot"),
                ("Vaccination & Immunization", "Flu / Pneumonia Shot"),
                ("Vaccination & Immunization", "Anti-Rabies (Animal Bite)"),

                ("Disease Screening", "BP / Blood Sugar Monitoring"),
                ("Disease Screening", "TB-DOTS Screening"),
                ("Disease Screening", "Dengue Seasonal Disease"),

                (AssistanceCategory, "Free Maintenance Medicines"),
                (AssistanceCategory, "PhilHealth Konsulta Registration"),
                (AssistanceCategory, "Medical Certificate / Referral")
            };

            foreach (var w in wanted)
            {
                bool exists = services.Any(s =>
                    SameName(s.ServiceName, w.Name));

                if (!exists)
                {
                    var service = new Service
                    {
                        Category = w.Category,
                        ServiceName = w.Name
                    };

                    context.Services.Add(service);
                    services.Add(service);
                }
            }

            context.SaveChanges();
        }

        private static void RenameExistingService(
            List<Service> services,
            string category,
            string newName,
            params string[] oldNames)
        {
            var existing = services.FirstOrDefault(s =>
                SameName(s.ServiceName, newName));

            if (existing != null)
            {
                existing.Category = category;
                return;
            }

            var legacy = services.FirstOrDefault(s =>
                oldNames.Any(name =>
                    SameName(s.ServiceName, name)));

            if (legacy != null)
            {
                legacy.ServiceName = newName;
                legacy.Category = category;
            }
        }

        private static bool SameName(
            string? first,
            string? second)
        {
            return string.Equals(
                first?.Trim(),
                second?.Trim(),
                StringComparison.OrdinalIgnoreCase
            );
        }
    }
}