using AttendanceSystem.Domain.Common;

namespace AttendanceSystem.Domain.Entities;

/// <summary>
/// Device binding for employee - one active device per employee
/// </summary>
public class DeviceBinding : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public string DeviceIdHash { get; set; } = string.Empty;
    public string? Platform { get; set; }
    public string? Model { get; set; }
    public string? OsVersion { get; set; }
    public string? AppVersion { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? LastUsedAt { get; set; }
    
    // Unbind information
    public DateTime? UnboundAt { get; set; }
    public string? UnboundBy { get; set; }
    public string? UnboundReason { get; set; }

    // Navigation properties
    public virtual Employee Employee { get; set; } = null!;
}
