using AttendanceSystem.Domain.Common;
using AttendanceSystem.Domain.Enums;

namespace AttendanceSystem.Domain.Entities;

/// <summary>
/// Audit log for tracking all system actions
/// </summary>
public class AuditLog : BaseEntity
{
    public Guid? EmployeeId { get; set; }
    public string? EmployeeEmail { get; set; }
    public AuditAction Action { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? AdditionalInfo { get; set; }

    // Navigation properties
    public virtual Employee? Employee { get; set; }
}
