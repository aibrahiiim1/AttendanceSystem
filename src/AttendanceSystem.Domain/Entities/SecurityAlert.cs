using AttendanceSystem.Domain.Common;
using AttendanceSystem.Domain.Enums;

namespace AttendanceSystem.Domain.Entities;

/// <summary>
/// Security alert for fraud detection and monitoring
/// </summary>
public class SecurityAlert : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public SecurityAlertType AlertType { get; set; }
    public Severity Severity { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Details { get; set; }
    
    // Location if applicable
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    
    // Device info
    public string? DeviceId { get; set; }
    public string? IpAddress { get; set; }
    
    // Resolution
    public bool IsResolved { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? ResolvedBy { get; set; }
    public string? Resolution { get; set; }

    // Navigation properties
    public virtual Employee Employee { get; set; } = null!;
}
