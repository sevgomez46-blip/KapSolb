namespace KapSolb.ViewModels
{
    public class StatisticsViewModel
    {
        public string Period { get; set; } = "This Month";
        public string? Department { get; set; }
        public List<string> Periods { get; set; } = new();
        public List<string> Departments { get; set; } = new();

        public int PatientsServed { get; set; }
        public int Appointments { get; set; }
        public int MedicineUsage { get; set; }
        public int AverageWait { get; set; }
        public string CompareText { get; set; } = "from last month";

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
        public string Name { get; set; } = string.Empty;        // shown in the row
        public string FilterName { get; set; } = string.Empty;  // matches the dropdown / Doctors page
        public int Visits { get; set; }
        public bool OnTrack { get; set; } = true;
    }
}