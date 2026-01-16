using AttendanceSystem.Domain.Common;

namespace AttendanceSystem.Domain.Entities;

/// <summary>
/// Defines shift assignment for a specific day in a work schedule
/// </summary>
public class WorkScheduleDay : BaseEntity
{
    public Guid WorkScheduleId { get; set; }
    
    /// <summary>
    /// Day of week (0 = Sunday, 1 = Monday, ..., 6 = Saturday)
    /// For rotating schedules, this represents day number in the rotation cycle
    /// </summary>
    public int DayOfWeek { get; set; }
    
    /// <summary>
    /// Shift assigned to this day (null = off day)
    /// </summary>
    public Guid? ShiftId { get; set; }
    
    /// <summary>
    /// Is this a working day?
    /// </summary>
    public bool IsWorkDay { get; set; } = true;
    
    /// <summary>
    /// Optional custom start time (overrides shift start time)
    /// </summary>
    public TimeSpan? CustomStartTime { get; set; }
    
    /// <summary>
    /// Optional custom end time (overrides shift end time)
    /// </summary>
    public TimeSpan? CustomEndTime { get; set; }
    
    // Override settings (null = use schedule/shift defaults)
    public bool? GraceEnabled { get; set; }
    public int? GraceMinutes { get; set; }
    public bool? OvertimeEnabled { get; set; }
    
    /// <summary>
    /// Special day type (regular, half-day, etc.)
    /// </summary>
    public WorkDayType DayType { get; set; } = WorkDayType.Regular;
    
    /// <summary>
    /// Notes about this day (e.g., "Early close Friday")
    /// </summary>
    public string? Notes { get; set; }

    // Navigation properties
    public virtual WorkSchedule WorkSchedule { get; set; } = null!;
    public virtual Shift? Shift { get; set; }
    
    // Helper properties
    public string DayName => ((DayOfWeek)DayOfWeek).ToString();
    
    public TimeSpan EffectiveStartTime => CustomStartTime ?? Shift?.StartTime ?? TimeSpan.Zero;
    public TimeSpan EffectiveEndTime => CustomEndTime ?? Shift?.EndTime ?? TimeSpan.Zero;
}

/// <summary>
/// Type of work day
/// </summary>
public enum WorkDayType
{
    Regular = 0,        // Normal working day
    HalfDay = 1,        // Half day
    OffDay = 2,         // Day off
    Holiday = 3,        // Public holiday
    CompanyHoliday = 4, // Company-specific holiday
    Training = 5,       // Training day
    Remote = 6          // Work from home day
}
