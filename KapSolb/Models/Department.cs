using System.ComponentModel.DataAnnotations;

namespace KapSolb.Models;

public class Department
{
    public int DepartmentId { get; set; }

    [Required, StringLength(50)]
    public string Name { get; set; } = "";

    public ICollection<Doctor> Doctors { get; set; } = new List<Doctor>();
    public ICollection<Service> Services { get; set; } = new List<Service>();
}