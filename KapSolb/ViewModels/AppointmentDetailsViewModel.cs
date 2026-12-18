namespace KapSolb.ViewModels
{
    public class AppointmentDetailsViewModel
    {
        public string Code { get; set; } = "";
        public string ServiceCategory { get; set; } = "";
        public string SpecificService { get; set; } = "";
        public string Name { get; set; } = "";
        public string BarangayHealthId { get; set; } = "";
        public DateTime Date { get; set; }
        public string? TimeSlot { get; set; }
        public string? Details { get; set; }
        public string Location { get; set; } = "Barangay Health Center";
        public string Status { get; set; } = "";

        // BE-13 / BE-15 / BE-16
        public string BookingFor { get; set; } = "Self";
        public string? PatientRelationship { get; set; }
        public string? PickupTime { get; set; }        // requests only
        public string? Notes { get; set; }             // requests only
        public string? PrescriptionRef { get; set; }   // requests only

        // Lucernas #1: clinic's reason when Rescheduled or Cancelled
        public string? StatusReason { get; set; }
    }
}