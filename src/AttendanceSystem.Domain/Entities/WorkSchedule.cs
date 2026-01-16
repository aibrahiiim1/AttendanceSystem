using AttendanceSystem.Domain.Common;

namespace AttendanceSystem.Domain.Entities;

/// <summary>
/// Work schedule - defines which shift applies on which day
/// Examples: Office Fixed Schedule, Weekly Rotating Schedule, Security 12x12 Schedule
/// </summary>
public class WorkSchedule : BaseEntity
{
    public Guid CompanyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Code { get; set; } = string.Empty;  // Short code like "OFF-FIX", "ROT-WK"
    
    // Schedule type
    public ScheduleType Type { get; set; } = ScheduleType.Fixed;
    
    // Rotation settings (for rotating schedules)
    public int? RotationDays { get; set; }  // e.g., 7 for weekly rotation
    public DateTime? RotationStartDate { get; set; }  // Base date for rotation calculation
    
    // Default settings (can be overridden per day)
    public bool DefaultGraceEnabled { get; set; } = true;
    public int DefaultGraceMinutes { get; set; } = 15;
    public bool DefaultOvertimeEnabled { get; set; } = false;
    
    // Work week settings
    public int WorkDaysPerWeek { get; set; } = 5;
    public decimal WorkHoursPerWeek { get; set; } = 40;
    
    // Audit
    public Guid CreatedByEmployeeId { get; set; }
    public Guid? ModifiedByEmployeeId { get; set; }
    
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public virtual Company Company { get; set; } = null!;
    public virtual Employee CreatedByEmployee { get; set; } = null!;
    public virtual Employee? ModifiedByEmployee { get; set; }
    public virtual ICollection<WorkScheduleDay> ScheduleDays { get; set; } = new List<WorkScheduleDay>();
    public virtual ICollection<EmployeeScheduleAssignment> Assignments { get; set; } = new List<EmployeeScheduleAssignment>();
}

/// <summary>
/// Type of work schedule
/// </summary>
public enum ScheduleType
{
    Fixed = 0,          // Same schedule every week (Office employees)
    Rotating = 1,       // Rotating shifts (Factory, Hospital)
    Flexible = 2,       // Core hours only (Remote workers)
    Compressed = 3,     // 4x10 or 9/80 schedules
    Split = 4,          // Split shifts (Restaurant)
    OnCall = 5          // On-call schedules
}
