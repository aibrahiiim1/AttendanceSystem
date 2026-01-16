using AttendanceSystem.Domain.Common;

namespace AttendanceSystem.Domain.Entities;

/// <summary>
/// Assignment of an employee to a work schedule
/// Supports start/end dates for temporary assignments and schedule history
/// </summary>
public class EmployeeScheduleAssignment : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public Guid WorkScheduleId { get; set; }
    
    /// <summary>
    /// When this schedule assignment starts
    /// </summary>
    public DateTime StartDate { get; set; }
    
    /// <summary>
    /// When this schedule assignment ends (null = ongoing/permanent)
    /// </summary>
    public DateTime? EndDate { get; set; }
    
    /// <summary>
    /// Priority for overlapping assignments (higher = takes precedence)
    /// Useful for temporary schedule overrides
    /// </summary>
    public int Priority { get; set; } = 0;
    
    /// <summary>
    /// Reason for this assignment
    /// </summary>
    public AssignmentReason Reason { get; set; } = AssignmentReason.Initial;
    
    /// <summary>
    /// Notes about this assignment
    /// </summary>
    public string? Notes { get; set; }
    
    // Audit trail
    public Guid AssignedByEmployeeId { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Who terminated this assignment (if ended)
    /// </summary>
    public Guid? TerminatedByEmployeeId { get; set; }
    public DateTime? TerminatedAt { get; set; }
    public string? TerminationReason { get; set; }
    
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public virtual Employee Employee { get; set; } = null!;
    public virtual WorkSchedule WorkSchedule { get; set; } = null!;
    public virtual Employee AssignedByEmployee { get; set; } = null!;
    public virtual Employee? TerminatedByEmployee { get; set; }
    
    // Helper properties
    public bool IsCurrent => IsActive && StartDate <= DateTime.Today && (!EndDate.HasValue || EndDate.Value >= DateTime.Today);
    public bool IsFuture => StartDate > DateTime.Today;
    public bool IsPast => EndDate.HasValue && EndDate.Value < DateTime.Today;
}

/// <summary>
/// Reason for schedule assignment
/// </summary>
public enum AssignmentReason
{
    Initial = 0,            // Initial assignment on hire
    Transfer = 1,           // Department/team transfer
    Promotion = 2,          // Role change
    TemporaryProject = 3,   // Temporary project assignment
    CoverageRequired = 4,   // Covering for absent colleague
    SeasonalChange = 5,     // Seasonal schedule change
    TrainingPeriod = 6,     // Training schedule
    ScheduleRotation = 7,   // Regular rotation
    EmployeeRequest = 8,    // Employee requested change
    ManagementDecision = 9, // Management decision
    Other = 99              // Other reason (see notes)
}
