using AttendanceSystem.Domain.Common;

namespace AttendanceSystem.Domain.Entities;

/// <summary>
/// Physical location/office of a company for geofencing
/// </summary>
public class CompanyLocation : BaseEntity
{
    public Guid CompanyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int RadiusMeters { get; set; } = 100;
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public virtual Company Company { get; set; } = null!;
    public virtual ICollection<EmployeeLocation> EmployeeLocations { get; set; } = new List<EmployeeLocation>();
}
