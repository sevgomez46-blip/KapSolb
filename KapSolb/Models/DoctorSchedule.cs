using System.Globalization;

namespace KapSolb.Models;

// Shared rules for doctor schedules (Doctors page and Dashboard use the same ones)
public static class DoctorSchedule
{
    // The clinic works Monday to Saturday
    public static readonly IReadOnlyList<string> WorkDays = new[] { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
    public const string DefaultDays = "Mon,Tue,Wed,Thu,Fri,Sat";

    private static readonly List<string> AllWeek = new() { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };

    // Today as "Mon", "Tue", ...
    public static string TodayCode => DateTime.Today.ToString("ddd", CultureInfo.InvariantCulture);

    // "Mon-Fri" or "Mon,Tue,Wed" -> ["Mon","Tue","Wed",...] (only Mon-Sat)
    public static List<string> ParseDays(string? dutyDays)
    {
        if (string.IsNullOrWhiteSpace(dutyDays)) return new List<string>();

        var text = dutyDays.Replace(" ", "");
        List<string> days;

        if (text.Contains('-') && !text.Contains(','))
        {
            var parts = text.Split('-');
            var from = AllWeek.IndexOf(parts[0]);
            var to = parts.Length > 1 ? AllWeek.IndexOf(parts[1]) : -1;
            days = from >= 0 && to >= from ? AllWeek.GetRange(from, to - from + 1) : new List<string>();
        }
        else
        {
            days = text.Split(',').ToList();
        }

        return WorkDays.Where(days.Contains).ToList();
    }

    // On duty today = marked available, not on leave, and today is one of their working days
    public static bool IsOnDutyToday(Doctor d) =>
        d.IsAvailable
        && (d.OnLeaveUntil == null || d.OnLeaveUntil.Value.Date < DateTime.Today)
        && ParseDays(d.DutyDays).Contains(TodayCode);
}