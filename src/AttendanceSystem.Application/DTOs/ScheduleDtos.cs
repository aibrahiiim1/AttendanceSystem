using AttendanceSystem.Domain.Entities;

namespace AttendanceSystem.Application.DTOs.Schedule;

#region Shift DTOs

/// <summary>
/// Shift DTO with full details
/// </summary>
public class ShiftDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public bool IsOvernight { get; set; }
    
    // Break settings
    public int BreakDurationMinutes { get; set; }
    public bool IsBreakPaid { get; set; }
    
    // Flexible settings
    public bool IsFlexible { get; set; }
    public string? CoreStartTime { get; set; }
    public string? CoreEndTime { get; set; }
    public int? FlexibleWindowMinutes { get; set; }
    
    // Grace settings
    public bool GraceEnabled { get; set; }
    public int GracePeriodMinutes { get; set; }
    
    // Early departure settings
    public bool EarlyDepartureTrackingEnabled { get; set; }
    public int EarlyDepartureThresholdMinutes { get; set; }
    
    // Overtime settings
    public bool OvertimeEnabled { get; set; }
    public int MinimumOvertimeMinutes { get; set; }
    public decimal OvertimeRateMultiplier { get; set; }
    public decimal DoubleOvertimeRateMultiplier { get; set; }
    public int MaxOvertimeMinutesPerDay { get; set; }
    
    // Calculated
    public int TotalShiftMinutes { get; set; }
    public int WorkingMinutes { get; set; }
    
    public bool IsActive { get; set; }
}

/// <summary>
/// Shift list item (compact)
/// </summary>
public class ShiftListItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public bool IsOvernight { get; set; }
    public bool GraceEnabled { get; set; }
    public int GracePeriodMinutes { get; set; }
    public bool OvertimeEnabled { get; set; }
    public bool IsActive { get; set; }
}

/// <summary>
/// Create shift request
/// </summary>
public class CreateShiftRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string StartTime { get; set; } = string.Empty;  // "08:00" format
    public string EndTime { get; set; } = string.Empty;    // "16:00" format
    public bool IsOvernight { get; set; } = false;
    
    // Break settings
    public int BreakDurationMinutes { get; set; } = 60;
    public bool IsBreakPaid { get; set; } = false;
    
    // Flexible settings
    public bool IsFlexible { get; set; } = false;
    public string? CoreStartTime { get; set; }
    public string? CoreEndTime { get; set; }
    public int? FlexibleWindowMinutes { get; set; }
    
    // Grace settings
    public bool GraceEnabled { get; set; } = true;
    public int GracePeriodMinutes { get; set; } = 15;
    
    // Early departure settings
    public bool EarlyDepartureTrackingEnabled { get; set; } = true;
    public int EarlyDepartureThresholdMinutes { get; set; } = 30;
    
    // Overtime settings
    public bool OvertimeEnabled { get; set; } = false;
    public int MinimumOvertimeMinutes { get; set; } = 30;
    public decimal OvertimeRateMultiplier { get; set; } = 1.5m;
    public decimal DoubleOvertimeRateMultiplier { get; set; } = 2.0m;
    public int MaxOvertimeMinutesPerDay { get; set; } = 240;
}

/// <summary>
/// Update shift request
/// </summary>
public class UpdateShiftRequest : CreateShiftRequest
{
    public bool IsActive { get; set; } = true;
}

#endregion

#region Work Schedule DTOs

/// <summary>
/// Work schedule DTO with full details
/// </summary>
public class WorkScheduleDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    
    // Rotation settings
    public int? RotationDays { get; set; }
    public DateTime? RotationStartDate { get; set; }
    
    // Default settings
    public bool DefaultGraceEnabled { get; set; }
    public int DefaultGraceMinutes { get; set; }
    public bool DefaultOvertimeEnabled { get; set; }
    
    // Work week
    public int WorkDaysPerWeek { get; set; }
    public decimal WorkHoursPerWeek { get; set; }
    
    // Schedule days
    public List<WorkScheduleDayDto> Days { get; set; } = new();
    
    // Stats
    public int AssignedEmployeesCount { get; set; }
    
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
}

/// <summary>
/// Work schedule list item (compact)
/// </summary>
public class WorkScheduleListItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public int WorkDaysPerWeek { get; set; }
    public decimal WorkHoursPerWeek { get; set; }
    public int AssignedEmployeesCount { get; set; }
    public bool IsActive { get; set; }
}

/// <summary>
/// Work schedule day DTO
/// </summary>
public class WorkScheduleDayDto
{
    public Guid? Id { get; set; }
    public int DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public Guid? ShiftId { get; set; }
    public string? ShiftName { get; set; }
    public bool IsWorkDay { get; set; }
    public string? CustomStartTime { get; set; }
    public string? CustomEndTime { get; set; }
    public bool? GraceEnabled { get; set; }
    public int? GraceMinutes { get; set; }
    public bool? OvertimeEnabled { get; set; }
    public string DayType { get; set; } = "Regular";
    public string? Notes { get; set; }
}

/// <summary>
/// Create work schedule request
/// </summary>
public class CreateWorkScheduleRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Code { get; set; }
    public string Type { get; set; } = "Fixed";  // Fixed, Rotating, Flexible, etc.
    
    // Rotation settings (for rotating schedules)
    public int? RotationDays { get; set; }
    public DateTime? RotationStartDate { get; set; }
    
    // Default settings
    public bool DefaultGraceEnabled { get; set; } = true;
    public int DefaultGraceMinutes { get; set; } = 15;
    public bool DefaultOvertimeEnabled { get; set; } = false;
    
    // Work week
    public int WorkDaysPerWeek { get; set; } = 5;
    public decimal WorkHoursPerWeek { get; set; } = 40;
    
    // Schedule days (0=Sunday to 6=Saturday)
    public List<CreateScheduleDayRequest> Days { get; set; } = new();
}

/// <summary>
/// Create schedule day request
/// </summary>
public class CreateScheduleDayRequest
{
    public int DayOfWeek { get; set; }
    public Guid? ShiftId { get; set; }
    public bool IsWorkDay { get; set; } = true;
    public string? CustomStartTime { get; set; }
    public string? CustomEndTime { get; set; }
    public bool? GraceEnabled { get; set; }
    public int? GraceMinutes { get; set; }
    public bool? OvertimeEnabled { get; set; }
    public string DayType { get; set; } = "Regular";
    public string? Notes { get; set; }
}

/// <summary>
/// Update work schedule request
/// </summary>
public class UpdateWorkScheduleRequest : CreateWorkScheduleRequest
{
    public bool IsActive { get; set; } = true;
}

#endregion

#region Employee Schedule Assignment DTOs

/// <summary>
/// Employee schedule assignment DTO
/// </summary>
public class EmployeeScheduleAssignmentDto
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string EmployeeCode { get; set; } = string.Empty;
    public Guid WorkScheduleId { get; set; }
    public string WorkScheduleName { get; set; } = string.Empty;
    public string WorkScheduleCode { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int Priority { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public bool IsCurrent { get; set; }
    public bool IsFuture { get; set; }
    public bool IsPast { get; set; }
    public bool IsActive { get; set; }
    public DateTime AssignedAt { get; set; }
    public string? AssignedBy { get; set; }
}

/// <summary>
/// Assign employee to schedule request
/// </summary>
public class AssignScheduleRequest
{
    public Guid EmployeeId { get; set; }
    public Guid WorkScheduleId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int Priority { get; set; } = 0;
    public string Reason { get; set; } = "Initial";
    public string? Notes { get; set; }
}

/// <summary>
/// Bulk assign employees to schedule
/// </summary>
public class BulkAssignScheduleRequest
{
    public List<Guid> EmployeeIds { get; set; } = new();
    public Guid WorkScheduleId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string Reason { get; set; } = "BulkAssignment";
    public string? Notes { get; set; }
}

/// <summary>
/// Terminate schedule assignment request
/// </summary>
public class TerminateAssignmentRequest
{
    public DateTime TerminationDate { get; set; }
    public string Reason { get; set; } = string.Empty;
}

#endregion

#region Employee Schedule View DTOs

/// <summary>
/// Employee's current schedule view
/// </summary>
public class MyScheduleDto
{
    public WorkScheduleDto? CurrentSchedule { get; set; }
    public TodayScheduleDto Today { get; set; } = new();
    public List<WeekScheduleDto> WeekSchedule { get; set; } = new();
    public List<EmployeeScheduleAssignmentDto> UpcomingChanges { get; set; } = new();
}

/// <summary>
/// Today's schedule for employee
/// </summary>
public class TodayScheduleDto
{
    public DateTime Date { get; set; }
    public string DayName { get; set; } = string.Empty;
    public bool IsWorkDay { get; set; }
    public string? ShiftName { get; set; }
    public string? StartTime { get; set; }
    public string? EndTime { get; set; }
    public bool GraceEnabled { get; set; }
    public int GraceMinutes { get; set; }
    public bool OvertimeEnabled { get; set; }
    public string DayType { get; set; } = "Regular";
    public string? Notes { get; set; }
}

/// <summary>
/// Week schedule item
/// </summary>
public class WeekScheduleDto
{
    public DateTime Date { get; set; }
    public int DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public bool IsWorkDay { get; set; }
    public bool IsToday { get; set; }
    public string? ShiftName { get; set; }
    public string? StartTime { get; set; }
    public string? EndTime { get; set; }
    public string DayType { get; set; } = "Regular";
}

#endregion

#region Attendance Calculation DTOs

/// <summary>
/// Calculated attendance for the day
/// </summary>
public class AttendanceCalculationDto
{
    public DateTime Date { get; set; }
    public Guid? ShiftId { get; set; }
    public string? ShiftName { get; set; }
    
    // Scheduled times
    public TimeSpan? ScheduledStart { get; set; }
    public TimeSpan? ScheduledEnd { get; set; }
    public int ScheduledMinutes { get; set; }
    
    // Actual times
    public DateTime? ActualClockIn { get; set; }
    public DateTime? ActualClockOut { get; set; }
    public int ActualMinutes { get; set; }
    
    // Late/Early
    public bool IsLate { get; set; }
    public int LateMinutes { get; set; }
    public bool GraceApplied { get; set; }
    public bool IsEarlyDeparture { get; set; }
    public int EarlyDepartureMinutes { get; set; }
    
    // Overtime
    public bool HasOvertime { get; set; }
    public int OvertimeMinutes { get; set; }
    public decimal OvertimeRate { get; set; }
    public bool IsDoubleOvertime { get; set; }
    
    // Summary
    public int RegularMinutes { get; set; }
    public int PaidMinutes { get; set; }
    public double TotalHours { get; set; }
    public double RegularHours { get; set; }
    public double OvertimeHours { get; set; }
}

#endregion
