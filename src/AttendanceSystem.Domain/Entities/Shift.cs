using AttendanceSystem.Domain.Common;

namespace AttendanceSystem.Domain.Entities;

/// <summary>
/// Work shift definition - reusable time template
/// </summary>
public class Shift : BaseEntity
{
    public Guid CompanyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    
    // Time settings
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public bool IsOvernight { get; set; } = false;
    
    // Break settings
    public int BreakDurationMinutes { get; set; } = 60;
    public bool IsBreakPaid { get; set; } = false;
    
    // Flexible shift settings
    public bool IsFlexible { get; set; } = false;
    public TimeSpan? CoreStartTime { get; set; }  // Core hours start (for flexible)
    public TimeSpan? CoreEndTime { get; set; }    // Core hours end (for flexible)
    public int? FlexibleWindowMinutes { get; set; } // How early/late can check in
    
    // Grace period settings (Late arrival tolerance)
    public bool GraceEnabled { get; set; } = true;
    public int GracePeriodMinutes { get; set; } = 15;
    
    // Early departure settings
    public bool EarlyDepartureTrackingEnabled { get; set; } = true;
    public int EarlyDepartureThresholdMinutes { get; set; } = 30;
    
    // Overtime settings
    public bool OvertimeEnabled { get; set; } = false;
    public int MinimumOvertimeMinutes { get; set; } = 30;  // Min minutes before OT counts
    public decimal OvertimeRateMultiplier { get; set; } = 1.5m;  // 1.5x pay
    public decimal DoubleOvertimeRateMultiplier { get; set; } = 2.0m;  // 2x pay (weekend/holiday)
    public int MaxOvertimeMinutesPerDay { get; set; } = 240;  // 4 hours max
    
    // Calculated properties
    public int TotalShiftMinutes => IsOvernight 
        ? (int)(TimeSpan.FromHours(24) - StartTime + EndTime).TotalMinutes
        : (int)(EndTime - StartTime).TotalMinutes;
    
    public int WorkingMinutes => TotalShiftMinutes - (IsBreakPaid ? 0 : BreakDurationMinutes);
    
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public virtual Company Company { get; set; } = null!;
    public virtual ICollection<EmployeeShift> EmployeeShifts { get; set; } = new List<EmployeeShift>();
    public virtual ICollection<WorkScheduleDay> ScheduleDays { get; set; } = new List<WorkScheduleDay>();
}
