using System.ComponentModel.DataAnnotations;

namespace KapSolb.Models;

public class Doctor
{
    public int DoctorId { get; set; }

    [Required, StringLength(80)]
    public string FullName { get; set; } = "";
    
    [Required, StringLength(30)]
    public string Position { get; set; } = "Doctor";   // Doctor, Nurse, BHW

    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    [StringLength(30)]
    public string? Room { get; set; }

    [StringLength(40)]
    public string DutyDays { get; set; } = "Mon,Tue,Wed,Thu,Fri";

    public TimeSpan? StartTime { get; set; }
    public TimeSpan? EndTime { get; set; }

    public bool IsAvailable { get; set; } = true;
    public DateTime? OnLeaveUntil { get; set; }

    [StringLength(50)]
    public string? AssignedPurok { get; set; }
}