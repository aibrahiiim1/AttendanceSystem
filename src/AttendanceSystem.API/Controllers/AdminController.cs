using System.Security.Claims;
using AttendanceSystem.Application.DTOs.Admin;
using AttendanceSystem.Application.Interfaces.Repositories;
using AttendanceSystem.Application.Interfaces.Services;
using AttendanceSystem.Application.Services;
using AttendanceSystem.Domain.Entities;
using AttendanceSystem.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AttendanceSystem.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,HR,Manager")]
public class AdminController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDeviceService _deviceService;
    private readonly IAuditService _auditService;
    private readonly ILogger<AdminController> _logger;

    public AdminController(
        IUnitOfWork unitOfWork,
        IDeviceService deviceService,
        IAuditService auditService,
        ILogger<AdminController> logger)
    {
        _unitOfWork = unitOfWork;
        _deviceService = deviceService;
        _auditService = auditService;
        _logger = logger;
    }

    #region Dashboard

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboardSummary()
    {
        var companyId = GetCompanyId();
        var userRole = GetUserRole();
        var today = DateTime.Today;

        var employees = await _unitOfWork.Employees.GetByCompanyAsync(companyId);
        var employeeList = employees.ToList();

        var todayAttendance = new List<AttendanceLog>();
        foreach (var emp in employeeList)
        {
            var attendance = await _unitOfWork.AttendanceLogs.GetByDateAsync(emp.Id, today);
            if (attendance != null)
                todayAttendance.Add(attendance);
        }

        var unresolvedAlerts = await _unitOfWork.SecurityAlerts.GetUnresolvedAsync();
        var recentRejections = await _unitOfWork.AttendanceRejections.GetRecentAsync(100);
        var locations = await _unitOfWork.CompanyLocations.GetByCompanyAsync(companyId);
        var shifts = await _unitOfWork.Shifts.GetByCompanyAsync(companyId);

        var summary = new DashboardSummaryDto
        {
            TotalEmployees = employeeList.Count,
            ActiveEmployees = employeeList.Count(e => e.IsActive),
            PresentToday = todayAttendance.Count(a => a.ClockInTime.HasValue),
            AbsentToday = employeeList.Count(e => e.IsActive) - todayAttendance.Count(a => a.ClockInTime.HasValue),
            LateToday = todayAttendance.Count(a => a.IsLate),
            PendingAlerts = unresolvedAlerts.Count(),
            RejectedAttempts = recentRejections.Count(r => r.AttemptTime >= today),
            TotalLocations = locations.Count(),
            TotalShifts = shifts.Count(),
            UserRole = userRole
        };

        return Ok(summary);
    }

    #endregion

    #region Employee Management

    [HttpGet("employees")]
    public async Task<IActionResult> GetEmployees([FromQuery] string? search = null, [FromQuery] Guid? departmentId = null)
    {
        var companyId = GetCompanyId();
        var employees = await _unitOfWork.Employees.GetByCompanyAsync(companyId);
        var employeeList = employees.ToList();

        if (!string.IsNullOrEmpty(search))
        {
            search = search.ToLower();
            employeeList = employeeList.Where(e =>
                e.FirstName.ToLower().Contains(search) ||
                e.LastName.ToLower().Contains(search) ||
                e.Email.ToLower().Contains(search) ||
                e.EmployeeCode.ToLower().Contains(search)).ToList();
        }

        if (departmentId.HasValue)
            employeeList = employeeList.Where(e => e.DepartmentId == departmentId.Value).ToList();

        var result = new List<EmployeeListItemDto>();
        foreach (var emp in employeeList)
        {
            var device = await _unitOfWork.DeviceBindings.GetActiveBindingAsync(emp.Id);
            result.Add(new EmployeeListItemDto
            {
                Id = emp.Id,
                EmployeeCode = emp.EmployeeCode,
                FullName = emp.FullName,
                Email = emp.Email,
                Department = emp.Department?.Name ?? "",
                Role = emp.Role.ToString(),
                IsActive = emp.IsActive,
                IsLocked = emp.IsLocked,
                HasDeviceBound = device != null,
                LastLoginAt = emp.LastLoginAt
            });
        }

        return Ok(result);
    }

    [HttpGet("employees/{id}")]
    public async Task<IActionResult> GetEmployeeDetails(Guid id)
    {
        var employee = await _unitOfWork.Employees.GetByIdWithDetailsAsync(id);
        if (employee == null)
            return NotFound(new { message = "Employee not found" });

        var device = await _unitOfWork.DeviceBindings.GetActiveBindingAsync(id);
        var shift = await _unitOfWork.Shifts.GetCurrentShiftAsync(id);
        var locations = await _unitOfWork.CompanyLocations.GetEmployeeLocationsAsync(id);

        var result = new EmployeeDetailsDto
        {
            Id = employee.Id,
            EmployeeCode = employee.EmployeeCode,
            FirstName = employee.FirstName,
            LastName = employee.LastName,
            Email = employee.Email,
            Phone = employee.Phone,
            Department = employee.Department?.Name ?? "",
            Company = employee.Company?.Name ?? "",
            Role = employee.Role.ToString(),
            IsActive = employee.IsActive,
            IsLocked = employee.IsLocked,
            LastLoginAt = employee.LastLoginAt,
            CurrentDevice = device != null ? new DeviceBindingDto
            {
                Id = device.Id,
                Platform = device.Platform ?? "",
                Model = device.Model ?? "",
                OsVersion = device.OsVersion,
                AppVersion = device.AppVersion,
                BoundAt = device.CreatedAt,
                LastUsedAt = device.LastUsedAt
            } : null,
            AssignedLocations = locations.Select(l => new AssignedLocationDto
            {
                Id = l.Id,
                Name = l.Name,
                Address = l.Address
            }).ToList(),
            CurrentShift = shift != null ? new ShiftInfoDto
            {
                Id = shift.Id,
                Name = shift.Name,
                StartTime = shift.StartTime.ToString(@"hh\:mm"),
                EndTime = shift.EndTime.ToString(@"hh\:mm")
            } : null
        };

        return Ok(result);
    }

    [HttpPost("employees/{id}/unbind-device")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> UnbindDevice(Guid id, [FromBody] UnbindDeviceRequest request)
    {
        var employee = await _unitOfWork.Employees.GetByIdAsync(id);
        if (employee == null)
            return NotFound(new { message = "Employee not found" });

        var adminEmail = User.FindFirst(ClaimTypes.Email)?.Value ?? "unknown";
        await _deviceService.UnbindDeviceAsync(id, adminEmail, request.Reason);

        return Ok(new { success = true, message = "Device unbound successfully" });
    }

    [HttpPost("employees/{id}/unlock")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> UnlockAccount(Guid id)
    {
        var employee = await _unitOfWork.Employees.GetByIdAsync(id);
        if (employee == null)
            return NotFound(new { message = "Employee not found" });

        employee.IsLocked = false;
        employee.LockoutEnd = null;
        employee.FailedLoginAttempts = 0;
        employee.ModifiedAt = DateTime.UtcNow;

        await _unitOfWork.Employees.UpdateAsync(employee);
        await _unitOfWork.SaveChangesAsync();

        return Ok(new { success = true, message = "Account unlocked successfully" });
    }

    [HttpPost("employees")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateEmployee([FromBody] CreateEmployeeRequest request)
    {
        var companyId = GetCompanyId();

        var existing = await _unitOfWork.Employees.GetByEmailAsync(request.Email);
        if (existing != null)
            return BadRequest(new { message = "Email already exists" });

        var (passwordHash, passwordSalt) = AuthService.HashPassword(request.Password);

        var employee = new Employee
        {
            Id = Guid.NewGuid(),
            EmployeeCode = request.EmployeeCode ?? $"EMP{DateTime.Now:yyyyMMddHHmmss}",
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            Phone = request.Phone,
            PasswordHash = passwordHash,
            PasswordSalt = passwordSalt,
            Role = Enum.Parse<UserRole>(request.Role),
            DepartmentId = request.DepartmentId ?? Guid.Empty,
            CompanyId = companyId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.Employees.AddAsync(employee);
        await _unitOfWork.SaveChangesAsync();

        return CreatedAtAction(nameof(GetEmployeeDetails), new { id = employee.Id }, 
            new { id = employee.Id, message = "Employee created successfully" });
    }

    [HttpPost("employees/{id}/assign-shift")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> AssignShift(Guid id, [FromBody] AssignShiftRequest request)
    {
        var employee = await _unitOfWork.Employees.GetByIdAsync(id);
        if (employee == null)
            return NotFound(new { message = "Employee not found" });

        var shift = await _unitOfWork.Shifts.GetByIdAsync(request.ShiftId);
        if (shift == null)
            return NotFound(new { message = "Shift not found" });

        var currentAssignments = await _unitOfWork.EmployeeShifts.GetByEmployeeAsync(id);
        foreach (var assignment in currentAssignments.Where(a => a.IsActive))
        {
            assignment.IsActive = false;
            assignment.EffectiveTo = DateTime.Today;
            await _unitOfWork.EmployeeShifts.UpdateAsync(assignment);
        }

        var newAssignment = new EmployeeShift
        {
            Id = Guid.NewGuid(),
            EmployeeId = id,
            ShiftId = request.ShiftId,
            EffectiveFrom = request.EffectiveFrom ?? DateTime.Today,
            EffectiveTo = request.EffectiveTo,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        await _unitOfWork.EmployeeShifts.AddAsync(newAssignment);
        await _unitOfWork.SaveChangesAsync();

        return Ok(new { success = true, message = "Shift assigned successfully" });
    }

    [HttpPost("employees/{id}/assign-location")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> AssignLocation(Guid id, [FromBody] AssignLocationRequest request)
    {
        var employee = await _unitOfWork.Employees.GetByIdAsync(id);
        if (employee == null)
            return NotFound(new { message = "Employee not found" });

        var location = await _unitOfWork.CompanyLocations.GetByIdAsync(request.LocationId);
        if (location == null)
            return NotFound(new { message = "Location not found" });

        var existingAssignment = await _unitOfWork.EmployeeLocations.GetByEmployeeAndLocationAsync(id, request.LocationId);
        if (existingAssignment != null && existingAssignment.IsActive)
            return BadRequest(new { message = "Employee already assigned to this location" });

        var assignment = new EmployeeLocation
        {
            Id = Guid.NewGuid(),
            EmployeeId = id,
            CompanyLocationId = request.LocationId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        await _unitOfWork.EmployeeLocations.AddAsync(assignment);
        await _unitOfWork.SaveChangesAsync();

        return Ok(new { success = true, message = "Location assigned successfully" });
    }

    #endregion

    #region Location Management

    [HttpGet("locations")]
    public async Task<IActionResult> GetLocations()
    {
        var companyId = GetCompanyId();
        var locations = await _unitOfWork.CompanyLocations.GetByCompanyAsync(companyId);

        var result = locations.Select(l => new LocationDto
        {
            Id = l.Id,
            Name = l.Name,
            Address = l.Address,
            Latitude = l.Latitude,
            Longitude = l.Longitude,
            RadiusMeters = l.RadiusMeters,
            IsActive = l.IsActive,
            CreatedAt = l.CreatedAt,
            ModifiedAt = l.ModifiedAt
        }).ToList();

        return Ok(result);
    }

    [HttpGet("locations/{id}")]
    public async Task<IActionResult> GetLocation(Guid id)
    {
        var location = await _unitOfWork.CompanyLocations.GetByIdAsync(id);
        if (location == null)
            return NotFound(new { message = "Location not found" });

        return Ok(new LocationDto
        {
            Id = location.Id,
            Name = location.Name,
            Address = location.Address,
            Latitude = location.Latitude,
            Longitude = location.Longitude,
            RadiusMeters = location.RadiusMeters,
            IsActive = location.IsActive,
            CreatedAt = location.CreatedAt,
            ModifiedAt = location.ModifiedAt
        });
    }

    [HttpPost("locations")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateLocation([FromBody] CreateLocationRequest request)
    {
        var companyId = GetCompanyId();

        var location = new CompanyLocation
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            Name = request.Name,
            Address = request.Address,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            RadiusMeters = request.RadiusMeters,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.CompanyLocations.AddAsync(location);
        
        // Auto-assign to all employees if requested
        if (request.AssignToAllEmployees)
        {
            var employees = await _unitOfWork.Employees.GetByCompanyAsync(companyId);
            foreach (var employee in employees.Where(e => e.IsActive))
            {
                var assignment = new EmployeeLocation
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = employee.Id,
                    CompanyLocationId = location.Id,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                await _unitOfWork.EmployeeLocations.AddAsync(assignment);
            }
        }
        
        await _unitOfWork.SaveChangesAsync();

        var adminEmail = User.FindFirst(ClaimTypes.Email)?.Value ?? "unknown";
        _logger.LogInformation("Location {LocationName} created by {Admin}, AssignToAll: {AssignToAll}", 
            location.Name, adminEmail, request.AssignToAllEmployees);

        return CreatedAtAction(nameof(GetLocation), new { id = location.Id }, new LocationDto
        {
            Id = location.Id,
            Name = location.Name,
            Address = location.Address,
            Latitude = location.Latitude,
            Longitude = location.Longitude,
            RadiusMeters = location.RadiusMeters,
            IsActive = location.IsActive,
            CreatedAt = location.CreatedAt
        });
    }

    [HttpPut("locations/{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateLocation(Guid id, [FromBody] UpdateLocationRequest request)
    {
        var location = await _unitOfWork.CompanyLocations.GetByIdAsync(id);
        if (location == null)
            return NotFound(new { message = "Location not found" });

        location.Name = request.Name ?? location.Name;
        location.Address = request.Address ?? location.Address;
        location.Latitude = request.Latitude ?? location.Latitude;
        location.Longitude = request.Longitude ?? location.Longitude;
        location.RadiusMeters = request.RadiusMeters ?? location.RadiusMeters;
        location.IsActive = request.IsActive ?? location.IsActive;
        location.ModifiedAt = DateTime.UtcNow;

        await _unitOfWork.CompanyLocations.UpdateAsync(location);
        await _unitOfWork.SaveChangesAsync();

        return Ok(new { success = true, message = "Location updated successfully" });
    }

    [HttpDelete("locations/{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteLocation(Guid id)
    {
        var location = await _unitOfWork.CompanyLocations.GetByIdAsync(id);
        if (location == null)
            return NotFound(new { message = "Location not found" });

        location.IsActive = false;
        location.ModifiedAt = DateTime.UtcNow;

        await _unitOfWork.CompanyLocations.UpdateAsync(location);
        await _unitOfWork.SaveChangesAsync();

        return Ok(new { success = true, message = "Location deleted successfully" });
    }

    #endregion

    #region Shift Management

    [HttpGet("shifts")]
    public async Task<IActionResult> GetShifts()
    {
        var companyId = GetCompanyId();
        var shifts = await _unitOfWork.Shifts.GetByCompanyAsync(companyId);

        var result = shifts.Select(s => new ShiftDto
        {
            Id = s.Id,
            Name = s.Name,
            StartTime = s.StartTime.ToString(@"hh\:mm"),
            EndTime = s.EndTime.ToString(@"hh\:mm"),
            GracePeriodMinutes = s.GracePeriodMinutes,
            EarlyDepartureThresholdMinutes = s.EarlyDepartureThresholdMinutes,
            IsOvernight = s.IsOvernight,
            IsActive = s.IsActive,
            CreatedAt = s.CreatedAt
        }).ToList();

        return Ok(result);
    }

    [HttpGet("shifts/{id}")]
    public async Task<IActionResult> GetShift(Guid id)
    {
        var shift = await _unitOfWork.Shifts.GetByIdAsync(id);
        if (shift == null)
            return NotFound(new { message = "Shift not found" });

        return Ok(new ShiftDto
        {
            Id = shift.Id,
            Name = shift.Name,
            StartTime = shift.StartTime.ToString(@"hh\:mm"),
            EndTime = shift.EndTime.ToString(@"hh\:mm"),
            GracePeriodMinutes = shift.GracePeriodMinutes,
            EarlyDepartureThresholdMinutes = shift.EarlyDepartureThresholdMinutes,
            IsOvernight = shift.IsOvernight,
            IsActive = shift.IsActive,
            CreatedAt = shift.CreatedAt
        });
    }

    [HttpPost("shifts")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateShift([FromBody] CreateShiftRequest request)
    {
        var companyId = GetCompanyId();

        if (!TimeSpan.TryParse(request.StartTime, out var startTime))
            return BadRequest(new { message = "Invalid start time format. Use HH:mm" });

        if (!TimeSpan.TryParse(request.EndTime, out var endTime))
            return BadRequest(new { message = "Invalid end time format. Use HH:mm" });

        var shift = new Shift
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            Name = request.Name,
            StartTime = startTime,
            EndTime = endTime,
            GracePeriodMinutes = request.GracePeriodMinutes ?? 15,
            EarlyDepartureThresholdMinutes = request.EarlyDepartureThresholdMinutes ?? 30,
            IsOvernight = request.IsOvernight ?? (endTime < startTime),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.Shifts.AddAsync(shift);
        await _unitOfWork.SaveChangesAsync();

        return CreatedAtAction(nameof(GetShift), new { id = shift.Id }, new ShiftDto
        {
            Id = shift.Id,
            Name = shift.Name,
            StartTime = shift.StartTime.ToString(@"hh\:mm"),
            EndTime = shift.EndTime.ToString(@"hh\:mm"),
            GracePeriodMinutes = shift.GracePeriodMinutes,
            EarlyDepartureThresholdMinutes = shift.EarlyDepartureThresholdMinutes,
            IsOvernight = shift.IsOvernight,
            IsActive = shift.IsActive,
            CreatedAt = shift.CreatedAt
        });
    }

    [HttpPut("shifts/{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateShift(Guid id, [FromBody] UpdateShiftRequest request)
    {
        var shift = await _unitOfWork.Shifts.GetByIdAsync(id);
        if (shift == null)
            return NotFound(new { message = "Shift not found" });

        if (!string.IsNullOrEmpty(request.StartTime) && TimeSpan.TryParse(request.StartTime, out var startTime))
            shift.StartTime = startTime;

        if (!string.IsNullOrEmpty(request.EndTime) && TimeSpan.TryParse(request.EndTime, out var endTime))
            shift.EndTime = endTime;

        shift.Name = request.Name ?? shift.Name;
        shift.GracePeriodMinutes = request.GracePeriodMinutes ?? shift.GracePeriodMinutes;
        shift.EarlyDepartureThresholdMinutes = request.EarlyDepartureThresholdMinutes ?? shift.EarlyDepartureThresholdMinutes;
        shift.IsOvernight = request.IsOvernight ?? shift.IsOvernight;
        shift.IsActive = request.IsActive ?? shift.IsActive;
        shift.ModifiedAt = DateTime.UtcNow;

        await _unitOfWork.Shifts.UpdateAsync(shift);
        await _unitOfWork.SaveChangesAsync();

        return Ok(new { success = true, message = "Shift updated successfully" });
    }

    [HttpDelete("shifts/{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteShift(Guid id)
    {
        var shift = await _unitOfWork.Shifts.GetByIdAsync(id);
        if (shift == null)
            return NotFound(new { message = "Shift not found" });

        shift.IsActive = false;
        shift.ModifiedAt = DateTime.UtcNow;

        await _unitOfWork.Shifts.UpdateAsync(shift);
        await _unitOfWork.SaveChangesAsync();

        return Ok(new { success = true, message = "Shift deleted successfully" });
    }

    #endregion

    #region Attendance Reports

    [HttpGet("attendance")]
    public async Task<IActionResult> GetAttendanceList(
        [FromQuery] DateTime? date = null,
        [FromQuery] Guid? departmentId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var targetDate = date ?? DateTime.Today;
        var companyId = GetCompanyId();
        var employees = await _unitOfWork.Employees.GetByCompanyAsync(companyId);
        var employeeList = employees.ToList();

        if (departmentId.HasValue)
            employeeList = employeeList.Where(e => e.DepartmentId == departmentId.Value).ToList();

        var result = new List<AttendanceListItemDto>();
        foreach (var emp in employeeList)
        {
            var attendance = await _unitOfWork.AttendanceLogs.GetByDateAsync(emp.Id, targetDate);
            result.Add(new AttendanceListItemDto
            {
                Id = attendance?.Id ?? Guid.Empty,
                EmployeeId = emp.Id,
                EmployeeCode = emp.EmployeeCode,
                EmployeeName = emp.FullName,
                Department = emp.Department?.Name ?? "",
                Date = targetDate,
                ClockInTime = attendance?.ClockInTime,
                ClockOutTime = attendance?.ClockOutTime,
                Status = attendance?.Status.ToString() ?? "Absent",
                IsLate = attendance?.IsLate ?? false,
                LateMinutes = attendance?.LateMinutes ?? 0,
                IsEarlyDeparture = attendance?.IsEarlyDeparture ?? false,
                TotalHoursWorked = attendance?.TotalHoursWorked
            });
        }

        var paged = result.OrderBy(a => a.EmployeeName).Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return Ok(new
        {
            items = paged,
            pagination = new { currentPage = page, pageSize, totalItems = result.Count, totalPages = (int)Math.Ceiling(result.Count / (double)pageSize) }
        });
    }

    [HttpGet("attendance/report")]
    public async Task<IActionResult> GetAttendanceReport([FromQuery] DateTime startDate, [FromQuery] DateTime endDate, [FromQuery] Guid? employeeId = null)
    {
        var companyId = GetCompanyId();
        var employees = await _unitOfWork.Employees.GetByCompanyAsync(companyId);
        var employeeList = employees.ToList();

        if (employeeId.HasValue)
            employeeList = employeeList.Where(e => e.Id == employeeId.Value).ToList();

        var report = new AttendanceReportDto
        {
            StartDate = startDate,
            EndDate = endDate,
            TotalDays = (int)(endDate - startDate).TotalDays + 1,
            TotalEmployees = employeeList.Count,
            EmployeeReports = new List<EmployeeAttendanceReportDto>()
        };

        foreach (var emp in employeeList)
        {
            var logs = await _unitOfWork.AttendanceLogs.GetByDateRangeAsync(emp.Id, startDate, endDate);
            var logList = logs.ToList();

            report.EmployeeReports.Add(new EmployeeAttendanceReportDto
            {
                EmployeeId = emp.Id,
                EmployeeName = emp.FullName,
                EmployeeCode = emp.EmployeeCode,
                Department = emp.Department?.Name ?? "",
                TotalPresent = logList.Count(l => l.Status == AttendanceStatus.ClockedIn || l.Status == AttendanceStatus.ClockedOut),
                TotalAbsent = report.TotalDays - logList.Count,
                TotalLate = logList.Count(l => l.IsLate),
                TotalEarlyDeparture = logList.Count(l => l.IsEarlyDeparture),
                TotalHoursWorked = logList.Sum(l => l.TotalHoursWorked ?? 0)
            });
        }

        report.TotalPresent = report.EmployeeReports.Sum(e => e.TotalPresent);
        report.TotalAbsent = report.EmployeeReports.Sum(e => e.TotalAbsent);
        report.TotalLate = report.EmployeeReports.Sum(e => e.TotalLate);

        return Ok(report);
    }

    #endregion

    #region Security & Alerts

    [HttpGet("security-alerts")]
    public async Task<IActionResult> GetSecurityAlerts([FromQuery] bool unresolvedOnly = true)
    {
        var alerts = await _unitOfWork.SecurityAlerts.GetUnresolvedAsync();

        var result = alerts.Select(a => new SecurityAlertListItemDto
        {
            Id = a.Id,
            EmployeeId = a.EmployeeId,
            EmployeeName = a.Employee?.FullName ?? "",
            AlertType = a.AlertType.ToString(),
            Severity = a.Severity.ToString(),
            Message = a.Message,
            CreatedAt = a.CreatedAt,
            IsResolved = a.IsResolved,
            ResolvedAt = a.ResolvedAt,
            ResolvedBy = a.ResolvedBy
        }).ToList();

        return Ok(result);
    }

    [HttpPost("security-alerts/{id}/resolve")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> ResolveAlert(Guid id, [FromBody] ResolveAlertRequest request)
    {
        var alert = await _unitOfWork.SecurityAlerts.GetByIdAsync(id);
        if (alert == null)
            return NotFound(new { message = "Alert not found" });

        var adminEmail = User.FindFirst(ClaimTypes.Email)?.Value ?? "unknown";
        await _unitOfWork.SecurityAlerts.ResolveAsync(id, adminEmail, request.Resolution);
        await _unitOfWork.SaveChangesAsync();

        return Ok(new { success = true, message = "Alert resolved successfully" });
    }

    [HttpGet("rejections")]
    public async Task<IActionResult> GetRejections([FromQuery] int count = 100)
    {
        var rejections = await _unitOfWork.AttendanceRejections.GetRecentAsync(count);

        var result = rejections.Select(r => new RejectionListItemDto
        {
            Id = r.Id,
            EmployeeId = r.EmployeeId,
            EmployeeName = r.Employee?.FullName ?? "",
            AttemptTime = r.AttemptTime,
            AttemptType = r.AttemptType,
            RejectionCode = r.RejectionCode.ToString(),
            RejectionMessage = r.RejectionMessage,
            MockLocationDetected = r.MockLocationDetected,
            EmulatorDetected = r.EmulatorDetected,
            RootDetected = r.RootDetected,
            VpnDetected = r.VpnDetected
        }).ToList();

        return Ok(result);
    }

    #endregion

    #region Department Management

    [HttpGet("departments")]
    public async Task<IActionResult> GetDepartments()
    {
        var companyId = GetCompanyId();
        var departments = await _unitOfWork.Departments.GetByCompanyAsync(companyId);

        var result = departments.Select(d => new DepartmentDto
        {
            Id = d.Id,
            Name = d.Name,
            Code = d.Code,
            IsActive = d.IsActive
        }).ToList();

        return Ok(result);
    }

    [HttpPost("departments")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateDepartment([FromBody] CreateDepartmentRequest request)
    {
        var companyId = GetCompanyId();

        var department = new Department
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            Name = request.Name,
            Code = request.Code ?? request.Name.ToUpper().Substring(0, Math.Min(request.Name.Length, 5)),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.Departments.AddAsync(department);
        await _unitOfWork.SaveChangesAsync();

        return CreatedAtAction(nameof(GetDepartments), new { id = department.Id }, new DepartmentDto
        {
            Id = department.Id,
            Name = department.Name,
            Code = department.Code,
            IsActive = department.IsActive
        });
    }

    #endregion

    #region Data Repair

    /// <summary>
    /// Assign all active locations to all employees who have no locations
    /// This fixes the "No locations assigned" issue
    /// </summary>
    [HttpPost("repair-locations")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> RepairEmployeeLocations()
    {
        var companyId = GetCompanyId();
        var employees = await _unitOfWork.Employees.GetByCompanyAsync(companyId);
        var locations = await _unitOfWork.CompanyLocations.GetByCompanyAsync(companyId);
        
        var locationsList = locations.ToList();
        var assignedCount = 0;
        var employeeCount = 0;

        foreach (var employee in employees)
        {
            // Check if employee has any locations
            var existingLocations = await _unitOfWork.CompanyLocations.GetEmployeeLocationsAsync(employee.Id);
            if (!existingLocations.Any())
            {
                employeeCount++;
                // Assign all locations to this employee
                foreach (var location in locationsList)
                {
                    var employeeLocation = new EmployeeLocation
                    {
                        Id = Guid.NewGuid(),
                        EmployeeId = employee.Id,
                        CompanyLocationId = location.Id,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };
                    await _unitOfWork.EmployeeLocations.AddAsync(employeeLocation);
                    assignedCount++;
                }
            }
        }

        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation($"Repair complete: Assigned {assignedCount} locations to {employeeCount} employees");

        return Ok(new
        {
            Success = true,
            Message = $"Assigned {assignedCount} locations to {employeeCount} employees",
            EmployeesFixed = employeeCount,
            LocationsAssigned = assignedCount
        });
    }

    /// <summary>
    /// Assign a specific location to all employees
    /// </summary>
    [HttpPost("locations/{locationId}/assign-all")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AssignLocationToAllEmployees(Guid locationId)
    {
        var companyId = GetCompanyId();
        var location = await _unitOfWork.CompanyLocations.GetByIdAsync(locationId);
        
        if (location == null || location.CompanyId != companyId)
        {
            return NotFound("Location not found");
        }

        var employees = await _unitOfWork.Employees.GetByCompanyAsync(companyId);
        var assignedCount = 0;

        foreach (var employee in employees)
        {
            // Check if already assigned
            var existingLocations = await _unitOfWork.CompanyLocations.GetEmployeeLocationsAsync(employee.Id);
            if (!existingLocations.Any(l => l.Id == locationId))
            {
                var employeeLocation = new EmployeeLocation
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = employee.Id,
                    CompanyLocationId = locationId,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                await _unitOfWork.EmployeeLocations.AddAsync(employeeLocation);
                assignedCount++;
            }
        }

        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation($"Assigned location {location.Name} to {assignedCount} employees");

        return Ok(new
        {
            Success = true,
            Message = $"Assigned {location.Name} to {assignedCount} employees",
            LocationName = location.Name,
            EmployeesAssigned = assignedCount
        });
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

    private string GetUserRole()
    {
        var roleClaim = User.FindFirst(ClaimTypes.Role);
        return roleClaim?.Value ?? "Employee";
    }

    private string GetIpAddress()
    {
        if (Request.Headers.ContainsKey("X-Forwarded-For"))
            return Request.Headers["X-Forwarded-For"].FirstOrDefault() ?? "unknown";
        return HttpContext.Connection.RemoteIpAddress?.MapToIPv4().ToString() ?? "unknown";
    }

    #endregion
}
