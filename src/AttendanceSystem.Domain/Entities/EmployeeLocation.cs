using AttendanceSystem.Domain.Common;

namespace AttendanceSystem.Domain.Entities;

/// <summary>
/// Many-to-many relationship between employees and locations
/// </summary>
public class EmployeeLocation : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public Guid CompanyLocationId { get; set; }
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public virtual Employee Employee { get; set; } = null!;
    public virtual CompanyLocation Location { get; set; } = null!;
}
