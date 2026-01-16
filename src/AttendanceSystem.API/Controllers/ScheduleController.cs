using System.Security.Claims;
using AttendanceSystem.Application.DTOs.Schedule;
using AttendanceSystem.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AttendanceSystem.API.Controllers;

/// <summary>
/// Schedule management controller
/// HR/Admin: Full access to create/edit schedules and assign employees
/// Employees: View their own schedule only
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ScheduleController : ControllerBase
{
    private readonly IScheduleService _scheduleService;
    private readonly ILogger<ScheduleController> _logger;

    public ScheduleController(IScheduleService scheduleService, ILogger<ScheduleController> logger)
    {
        _scheduleService = scheduleService;
        _logger = logger;
    }

    #region Shifts (Admin/HR only)

    /// <summary>
    /// Get all shifts for the company
    /// </summary>
    [HttpGet("shifts")]
    [Authorize(Roles = "Admin,HR,Manager")]
    public async Task<IActionResult> GetShifts()
    {
        var companyId = GetCompanyId();
        var shifts = await _scheduleService.GetShiftsByCompanyAsync(companyId);
        return Ok(shifts);
    }

    /// <summary>
    /// Get shift by ID
    /// </summary>
    [HttpGet("shifts/{id}")]
    [Authorize(Roles = "Admin,HR,Manager")]
    public async Task<IActionResult> GetShift(Guid id)
    {
        var shift = await _scheduleService.GetShiftByIdAsync(id);
        if (shift == null)
            return NotFound("Shift not found");
        return Ok(shift);
    }

    /// <summary>
    /// Create a new shift
    /// </summary>
    [HttpPost("shifts")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> CreateShift([FromBody] CreateShiftRequest request)
    {
        var companyId = GetCompanyId();
        
        try
        {
            var shift = await _scheduleService.CreateShiftAsync(companyId, request);
            _logger.LogInformation("Shift created: {ShiftName} by {UserId}", request.Name, GetEmployeeId());
            return CreatedAtAction(nameof(GetShift), new { id = shift.Id }, shift);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating shift");
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Update a shift
    /// </summary>
    [HttpPut("shifts/{id}")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> UpdateShift(Guid id, [FromBody] UpdateShiftRequest request)
    {
        try
        {
            var shift = await _scheduleService.UpdateShiftAsync(id, request);
            if (shift == null)
                return NotFound("Shift not found");
            
            _logger.LogInformation("Shift updated: {ShiftId} by {UserId}", id, GetEmployeeId());
            return Ok(shift);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating shift {ShiftId}", id);
            return BadRequest(ex.Message);
        }
    }

    #endregion

    #region Work Schedules (Admin/HR only)

    /// <summary>
    /// Get all work schedules for the company
    /// </summary>
    [HttpGet("work-schedules")]
    [Authorize(Roles = "Admin,HR,Manager")]
    public async Task<IActionResult> GetWorkSchedules()
    {
        var companyId = GetCompanyId();
        var schedules = await _scheduleService.GetWorkSchedulesByCompanyAsync(companyId);
        return Ok(schedules);
    }

    /// <summary>
    /// Get work schedule by ID with full details
    /// </summary>
    [HttpGet("work-schedules/{id}")]
    [Authorize(Roles = "Admin,HR,Manager")]
    public async Task<IActionResult> GetWorkSchedule(Guid id)
    {
        var schedule = await _scheduleService.GetWorkScheduleByIdAsync(id);
        if (schedule == null)
            return NotFound("Work schedule not found");
        return Ok(schedule);
    }

    /// <summary>
    /// Create a new work schedule
    /// </summary>
    [HttpPost("work-schedules")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> CreateWorkSchedule([FromBody] CreateWorkScheduleRequest request)
    {
        var companyId = GetCompanyId();
        var employeeId = GetEmployeeId();
        
        try
        {
            var schedule = await _scheduleService.CreateWorkScheduleAsync(companyId, employeeId, request);
            _logger.LogInformation("Work schedule created: {ScheduleName} by {UserId}", request.Name, employeeId);
            return CreatedAtAction(nameof(GetWorkSchedule), new { id = schedule.Id }, schedule);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating work schedule");
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Update a work schedule
    /// </summary>
    [HttpPut("work-schedules/{id}")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> UpdateWorkSchedule(Guid id, [FromBody] UpdateWorkScheduleRequest request)
    {
        var employeeId = GetEmployeeId();
        
        try
        {
            var schedule = await _scheduleService.UpdateWorkScheduleAsync(id, employeeId, request);
            if (schedule == null)
                return NotFound("Work schedule not found");
            
            _logger.LogInformation("Work schedule updated: {ScheduleId} by {UserId}", id, employeeId);
            return Ok(schedule);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating work schedule {ScheduleId}", id);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Get employees assigned to a schedule
    /// </summary>
    [HttpGet("work-schedules/{id}/assignments")]
    [Authorize(Roles = "Admin,HR,Manager")]
    public async Task<IActionResult> GetScheduleAssignments(Guid id)
    {
        var assignments = await _scheduleService.GetScheduleAssignmentsAsync(id);
        return Ok(assignments);
    }

    #endregion

    #region Schedule Assignments (Admin/HR only)

    /// <summary>
    /// Assign an employee to a schedule
    /// </summary>
    [HttpPost("assignments")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> AssignSchedule([FromBody] AssignScheduleRequest request)
    {
        var assignedById = GetEmployeeId();
        
        try
        {
            var assignment = await _scheduleService.AssignScheduleAsync(assignedById, request);
            _logger.LogInformation("Schedule assigned: Employee {EmployeeId} to Schedule {ScheduleId} by {UserId}", 
                request.EmployeeId, request.WorkScheduleId, assignedById);
            return Ok(assignment);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning schedule");
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Bulk assign multiple employees to a schedule
    /// </summary>
    [HttpPost("assignments/bulk")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> BulkAssignSchedule([FromBody] BulkAssignScheduleRequest request)
    {
        var assignedById = GetEmployeeId();
        
        try
        {
            var assignments = await _scheduleService.BulkAssignScheduleAsync(assignedById, request);
            _logger.LogInformation("Bulk schedule assignment: {Count} employees to Schedule {ScheduleId} by {UserId}", 
                request.EmployeeIds.Count, request.WorkScheduleId, assignedById);
            return Ok(assignments);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error bulk assigning schedule");
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Terminate a schedule assignment
    /// </summary>
    [HttpPost("assignments/{id}/terminate")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> TerminateAssignment(Guid id, [FromBody] TerminateAssignmentRequest request)
    {
        var terminatedById = GetEmployeeId();
        
        try
        {
            var success = await _scheduleService.TerminateAssignmentAsync(id, terminatedById, request);
            if (!success)
                return NotFound("Assignment not found");
            
            _logger.LogInformation("Schedule assignment terminated: {AssignmentId} by {UserId}", id, terminatedById);
            return Ok(new { Success = true, Message = "Assignment terminated" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error terminating assignment {AssignmentId}", id);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Get schedule assignments for an employee
    /// </summary>
    [HttpGet("employees/{employeeId}/assignments")]
    [Authorize(Roles = "Admin,HR,Manager")]
    public async Task<IActionResult> GetEmployeeAssignments(Guid employeeId)
    {
        var assignments = await _scheduleService.GetEmployeeAssignmentsAsync(employeeId);
        return Ok(assignments);
    }

    #endregion

    #region Employee Schedule View (All authenticated users)

    /// <summary>
    /// Get current user's schedule (for employees to view their own schedule)
    /// </summary>
    [HttpGet("my-schedule")]
    public async Task<IActionResult> GetMySchedule()
    {
        var employeeId = GetEmployeeId();
        var schedule = await _scheduleService.GetEmployeeScheduleAsync(employeeId);
        return Ok(schedule);
    }

    /// <summary>
    /// Get current user's schedule for today
    /// </summary>
    [HttpGet("my-schedule/today")]
    public async Task<IActionResult> GetMyTodaySchedule()
    {
        var employeeId = GetEmployeeId();
        var today = await _scheduleService.GetTodayScheduleAsync(employeeId);
        
        if (today == null)
            return Ok(new TodayScheduleDto 
            { 
                Date = DateTime.Today, 
                DayName = DateTime.Today.DayOfWeek.ToString(),
                IsWorkDay = false,
                Notes = "No schedule assigned"
            });
        
        return Ok(today);
    }

    /// <summary>
    /// Calculate attendance for a specific date (for testing/preview)
    /// </summary>
    [HttpPost("calculate-attendance")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> CalculateAttendance([FromBody] CalculateAttendanceRequest request)
    {
        var result = await _scheduleService.CalculateAttendanceAsync(
            request.EmployeeId, 
            request.Date, 
            request.ClockIn, 
            request.ClockOut);
        return Ok(result);
    }

    #endregion

    #region Helpers

    private Guid GetCompanyId()
    {
        var claim = User.FindFirst("company_id");
        if (claim == null || !Guid.TryParse(claim.Value, out var companyId))
            throw new UnauthorizedAccessException("Invalid token - company not found");
        return companyId;
    }

    private Guid GetEmployeeId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (claim == null || !Guid.TryParse(claim.Value, out var employeeId))
            throw new UnauthorizedAccessException("Invalid token - employee not found");
        return employeeId;
    }

    #endregion
}

/// <summary>
/// Request to calculate attendance
/// </summary>
public class CalculateAttendanceRequest
{
    public Guid EmployeeId { get; set; }
    public DateTime Date { get; set; }
    public DateTime? ClockIn { get; set; }
    public DateTime? ClockOut { get; set; }
}
