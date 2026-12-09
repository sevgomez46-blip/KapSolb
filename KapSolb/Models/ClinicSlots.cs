namespace KapSolb.Models;

// The clinic's booking time slots. Residents and admins use the same two slots.
public static class ClinicSlots
{
    public const string Morning = "Morning (8:00 AM - 11:00 AM)";
    public const string Afternoon = "Afternoon (1:00 PM - 4:00 PM)";

    public static readonly IReadOnlyList<string> All = new[] { Morning, Afternoon };

    public static bool IsValid(string? slot) => slot == Morning || slot == Afternoon;

    // Older appointments may have slightly different slot text, so these only look for "Afternoon"
    public static bool IsAfternoon(string? slot) =>
        slot != null && slot.Contains("Afternoon", StringComparison.OrdinalIgnoreCase);

    public static string Normalize(string? slot) => IsAfternoon(slot) ? Afternoon : Morning;

    // Morning first, then Afternoon (for sorting)
    public static int Rank(string? slot) => IsAfternoon(slot) ? 1 : 0;

    public static TimeSpan StartOf(string? slot) => IsAfternoon(slot) ? new TimeSpan(13, 0, 0) : new TimeSpan(8, 0, 0);
    public static TimeSpan EndOf(string? slot) => IsAfternoon(slot) ? new TimeSpan(16, 0, 0) : new TimeSpan(11, 0, 0);

    // A slot can still be booked until it ends (Morning until 11:00 AM, Afternoon until 4:00 PM)
    public static bool IsStillOpen(DateTime date, string? slot)
    {
        if (date.Date < DateTime.Today) return false;
        if (date.Date > DateTime.Today) return true;
        return DateTime.Now.TimeOfDay < EndOf(slot);
    }
}