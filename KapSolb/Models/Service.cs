using System.ComponentModel.DataAnnotations;

namespace KapSolb.Models;

public class Service
{
    public int ServiceId { get; set; }

    [Required, StringLength(60)]
    public string Category { get; set; } = "";

    [Required, StringLength(80)]
    public string ServiceName { get; set; } = "";

    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }
}