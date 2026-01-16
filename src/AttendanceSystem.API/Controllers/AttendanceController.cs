using System.Security.Claims;
using AttendanceSystem.Application.DTOs.Attendance;
using AttendanceSystem.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AttendanceSystem.API.Controllers;

/// <summary>
/// Attendance controller for clock in, clock out, status, and history
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AttendanceController : ControllerBase
{
    private readonly IAttendanceService _attendanceService;
    private readonly ILogger<AttendanceController> _logger;

    public AttendanceController(IAttendanceService attendanceService, ILogger<AttendanceController> logger)
    {
        _attendanceService = attendanceService;
        _logger = logger;
    }

    /// <summary>
    /// Record clock in with location and security validation
    /// </summary>
    [HttpPost("clock-in")]
    [ProducesResponseType(typeof(ClockInResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ClockInResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ClockInResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ClockIn([FromBody] ClockInRequest request)
    {
        var employeeId = GetEmployeeId();
        var ipAddress = GetIpAddress();

        _logger.LogInformation("Clock in attempt for employee {EmployeeId}", employeeId);

        var result = await _attendanceService.ClockInAsync(employeeId, request, ipAddress);

        if (!result.Success)
        {
            _logger.LogWarning("Clock in failed for employee {EmployeeId}: {RejectionCode}", 
                employeeId, result.RejectionCode);
            
            return result.RejectionCode switch
            {
                "OUTSIDE_GEOFENCE" or "MOCK_LOCATION_DETECTED" or "EMULATOR_DETECTED" 
                    or "ROOTED_DEVICE" or "VPN_DETECTED" or "DEVICE_MISMATCH" => StatusCode(403, result),
                _ => BadRequest(result)
            };
        }

        _logger.LogInformation("Clock in successful for employee {EmployeeId}", employeeId);
        return Ok(result);
    }

    /// <summary>
    /// Record clock out with location and security validation
    /// </summary>
    [HttpPost("clock-out")]
    [ProducesResponseType(typeof(ClockOutResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ClockOutResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ClockOutResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ClockOut([FromBody] ClockOutRequest request)
    {
        var employeeId = GetEmployeeId();
        var ipAddress = GetIpAddress();

        _logger.LogInformation("Clock out attempt for employee {EmployeeId}", employeeId);

        var result = await _attendanceService.ClockOutAsync(employeeId, request, ipAddress);

        if (!result.Success)
        {
            _logger.LogWarning("Clock out failed for employee {EmployeeId}: {RejectionCode}",
                employeeId, result.RejectionCode);

            return result.RejectionCode switch
            {
                "OUTSIDE_GEOFENCE" or "MOCK_LOCATION_DETECTED" or "EMULATOR_DETECTED"
                    or "ROOTED_DEVICE" or "VPN_DETECTED" or "DEVICE_MISMATCH" => StatusCode(403, result),
                _ => BadRequest(result)
            };
        }

        _logger.LogInformation("Clock out successful for employee {EmployeeId}", employeeId);
        return Ok(result);
    }

    /// <summary>
    /// Get current attendance status for today
    /// </summary>
    [HttpGet("status")]
    [ProducesResponseType(typeof(AttendanceStatusResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatus()
    {
        var employeeId = GetEmployeeId();
        var result = await _attendanceService.GetStatusAsync(employeeId);
        return Ok(result);
    }

    /// <summary>
    /// Get paginated attendance history
    /// </summary>
    [HttpGet("history")]
    [ProducesResponseType(typeof(AttendanceHistoryResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHistory(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var employeeId = GetEmployeeId();
        
        // Limit page size
        pageSize = Math.Min(pageSize, 100);
        
        var result = await _attendanceService.GetHistoryAsync(employeeId, fromDate, toDate, page, pageSize);
        return Ok(result);
    }

    /// <summary>
    /// Get employee's assigned locations for geofence preview
    /// </summary>
    [HttpGet("locations")]
    [ProducesResponseType(typeof(List<LocationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLocations()
    {
        var employeeId = GetEmployeeId();
        var result = await _attendanceService.GetEmployeeLocationsAsync(employeeId);
        return Ok(new { locations = result });
    }

    private Guid GetEmployeeId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
        if (claim == null || !Guid.TryParse(claim.Value, out var employeeId))
        {
            throw new UnauthorizedAccessException("Invalid token");
        }
        return employeeId;
    }

    private string GetIpAddress()
    {
        if (Request.Headers.ContainsKey("X-Forwarded-For"))
            return Request.Headers["X-Forwarded-For"].FirstOrDefault() ?? "unknown";

        return HttpContext.Connection.RemoteIpAddress?.MapToIPv4().ToString() ?? "unknown";
    }
}
