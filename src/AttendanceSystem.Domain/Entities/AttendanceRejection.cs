using AttendanceSystem.Domain.Common;
using AttendanceSystem.Domain.Enums;

namespace AttendanceSystem.Domain.Entities;

/// <summary>
/// Failed attendance attempt record for audit and security
/// </summary>
public class AttendanceRejection : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public DateTime AttemptTime { get; set; }
    public string AttemptType { get; set; } = string.Empty; // ClockIn or ClockOut
    
    // Location data
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public double? Accuracy { get; set; }
    
    // Rejection details
    public RejectionCode RejectionCode { get; set; }
    public string RejectionMessage { get; set; } = string.Empty;
    
    // Security flags
    public bool MockLocationDetected { get; set; }
    public bool EmulatorDetected { get; set; }
    public bool RootDetected { get; set; }
    public bool VpnDetected { get; set; }
    public bool DeveloperOptionsEnabled { get; set; }
    public bool UsbDebuggingEnabled { get; set; }
    
    // Device and network info
    public string? DeviceId { get; set; }
    public string? IpAddress { get; set; }
    public string? DeviceInfo { get; set; }

    // Navigation properties
    public virtual Employee Employee { get; set; } = null!;
}
