using AttendanceSystem.Domain.Common;
using AttendanceSystem.Domain.Enums;

namespace AttendanceSystem.Domain.Entities;

/// <summary>
/// Daily attendance record for an employee
/// </summary>
public class AttendanceLog : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public DateTime AttendanceDate { get; set; }
    
    // Schedule reference
    public Guid? WorkScheduleId { get; set; }
    public Guid? ShiftId { get; set; }
    public TimeSpan? ScheduledStartTime { get; set; }
    public TimeSpan? ScheduledEndTime { get; set; }
    
    // Clock in details
    public DateTime? ClockInTime { get; set; }
    public decimal? ClockInLatitude { get; set; }
    public decimal? ClockInLongitude { get; set; }
    public double? ClockInAccuracy { get; set; }
    public Guid? ClockInLocationId { get; set; }
    public string? ClockInDeviceId { get; set; }
    public string? ClockInIpAddress { get; set; }
    
    // Clock out details
    public DateTime? ClockOutTime { get; set; }
    public decimal? ClockOutLatitude { get; set; }
    public decimal? ClockOutLongitude { get; set; }
    public double? ClockOutAccuracy { get; set; }
    public Guid? ClockOutLocationId { get; set; }
    public string? ClockOutDeviceId { get; set; }
    public string? ClockOutIpAddress { get; set; }
    
    // Status and late tracking
    public AttendanceStatus Status { get; set; } = AttendanceStatus.NotClockedIn;
    public bool IsLate { get; set; }
    public int LateMinutes { get; set; }
    public bool GraceApplied { get; set; }  // Was grace period applied?
    public bool IsEarlyDeparture { get; set; }
    public int EarlyDepartureMinutes { get; set; }
    
    // Overtime tracking
    public bool HasOvertime { get; set; }
    public int OvertimeMinutes { get; set; }
    public decimal OvertimeRate { get; set; } = 1.5m;  // Rate multiplier used
    public bool IsDoubleOvertime { get; set; }  // Weekend/Holiday OT
    
    // Break tracking
    public int BreakMinutesTaken { get; set; }
    public int BreakMinutesAllowed { get; set; }
    
    // Work hours calculation
    public int ScheduledMinutes { get; set; }  // Expected work minutes
    public int ActualMinutes { get; set; }     // Actual worked minutes
    public int RegularMinutes { get; set; }    // Regular (non-OT) minutes
    public int PaidMinutes { get; set; }       // Total paid minutes (reg + OT adjusted)
    
    // Notes
    public string? Notes { get; set; }
    public string? SupervisorNotes { get; set; }
    
    // Approval (for manual adjustments)
    public bool RequiresApproval { get; set; }
    public bool IsApproved { get; set; }
    public Guid? ApprovedByEmployeeId { get; set; }
    public DateTime? ApprovedAt { get; set; }

    // Navigation properties
    public virtual Employee Employee { get; set; } = null!;
    public virtual WorkSchedule? WorkSchedule { get; set; }
    public virtual Shift? Shift { get; set; }
    public virtual CompanyLocation? ClockInLocation { get; set; }
    public virtual CompanyLocation? ClockOutLocation { get; set; }
    public virtual Employee? ApprovedByEmployee { get; set; }

    // Computed properties
    public double? TotalHoursWorked => ClockInTime.HasValue && ClockOutTime.HasValue
        ? (ClockOutTime.Value - ClockInTime.Value).TotalHours
        : null;
    
    public double? RegularHoursWorked => RegularMinutes / 60.0;
    public double? OvertimeHoursWorked => OvertimeMinutes / 60.0;
}
