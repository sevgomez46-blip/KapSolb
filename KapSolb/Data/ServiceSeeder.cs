using KapSolb.Models;

namespace KapSolb.Data
{
    public static class ServiceSeeder
    {
        public const string AssistanceCategory = "Medicine & Assistance";

        // Adds any missing services from the Figma list.
        // Safe to run on every startup: existing services are skipped.
        public static void EnsureServices(ApplicationDbContext context)
        {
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
                ("Disease Screening", "Dengue / Seasonal Diseases"),

                (AssistanceCategory, "Free Maintenance Medicines"),
                (AssistanceCategory, "PhilHealth Konsulta Registration"),
                (AssistanceCategory, "Medical Certificate / Referral")
            };

            var existing = context.Services
                .Select(s => s.ServiceName.ToLower())
                .ToList();

            foreach (var w in wanted)
            {
                if (!existing.Contains(w.Name.ToLower()))
                {
                    context.Services.Add(new Service
                    {
                        Category = w.Category,
                        ServiceName = w.Name
                    });
                }
            }

            context.SaveChanges();
        }
    }
}
