namespace KapSolb.ViewModels
{
    public class StatisticsViewModel
    {
        public string Period { get; set; } = "This Month";
        public string? Department { get; set; }
        public List<string> Periods { get; set; } = new();
        public List<string> Departments { get; set; } = new();

        public string RangeText { get; set; } = string.Empty;     // e.g., "Dec 1, 2026 – Dec 31, 2026"
        public string CompareText { get; set; } = "from last month";

        // Top cards
        public int PatientsServed { get; set; }        // confirmed/completed appointments + claimed requests
        public string ServedChangeText { get; set; } = string.Empty;
        public int Appointments { get; set; }
        public string AppointmentsChangeText { get; set; } = string.Empty;
        public int MedicineGivenOut { get; set; }      // pcs taken out of stock
        public int ClaimedRequests { get; set; }

        // Chart (weekly for This Month, monthly otherwise)
        public string ChartTitle { get; set; } = "Monthly activity";
        public string ChartCaption { get; set; } = string.Empty;
        public List<MonthBarViewModel> Months { get; set; } = new();

        public List<DepartmentSummaryViewModel> Summary { get; set; } = new();
    }

    public class MonthBarViewModel
    {
        public string Label { get; set; } = string.Empty;
        public int Value { get; set; }
        public int Percent { get; set; }
        public bool IsTop { get; set; }
    }

    public class DepartmentSummaryViewModel
    {
        public string Name { get; set; } = string.Empty;
        public string FilterName { get; set; } = string.Empty;
        public int Visits { get; set; }
        public int DutyDays { get; set; }            // days in the period with at least one doctor on duty
        public int DutyDaysPerMonth { get; set; }
        public int MonthsInPeriod { get; set; } = 1;
    }
}