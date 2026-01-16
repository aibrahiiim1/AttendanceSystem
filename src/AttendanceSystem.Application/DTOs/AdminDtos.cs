namespace AttendanceSystem.Application.DTOs.Admin;

/// <summary>
/// Dashboard summary for admin
/// </summary>
public class DashboardSummaryDto
{
    public int TotalEmployees { get; set; }
    public int ActiveEmployees { get; set; }
    public int PresentToday { get; set; }
    public int AbsentToday { get; set; }
    public int LateToday { get; set; }
    public int PendingAlerts { get; set; }
    public int RejectedAttempts { get; set; }
    public int TotalLocations { get; set; }
    public int TotalShifts { get; set; }
    public string UserRole { get; set; } = string.Empty;
}

/// <summary>
/// Employee list item for admin
/// </summary>
public class EmployeeListItemDto
{
    public Guid Id { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsLocked { get; set; }
    public bool HasDeviceBound { get; set; }
    public DateTime? LastLoginAt { get; set; }
}

/// <summary>
/// Employee details for admin
/// </summary>
public class EmployeeDetailsDto
{
    public Guid Id { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Department { get; set; } = string.Empty;
    public string Company { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsLocked { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DeviceBindingDto? CurrentDevice { get; set; }
    public List<AssignedLocationDto> AssignedLocations { get; set; } = new();
    public ShiftInfoDto? CurrentShift { get; set; }
}

/// <summary>
/// Device binding info for admin
/// </summary>
public class DeviceBindingDto
{
    public Guid Id { get; set; }
    public string Platform { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string? OsVersion { get; set; }
    public string? AppVersion { get; set; }
    public DateTime BoundAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
}

/// <summary>
/// Assigned location for employee
/// </summary>
public class AssignedLocationDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
}

/// <summary>
/// Shift info for employee
/// </summary>
public class ShiftInfoDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
}

#region Location DTOs

/// <summary>
/// Company location DTO
/// </summary>
public class LocationDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int RadiusMeters { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ModifiedAt { get; set; }
}

/// <summary>
/// Create location request (Admin only)
/// </summary>
public class CreateLocationRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int RadiusMeters { get; set; } = 100;
    public bool AssignToAllEmployees { get; set; } = true; // Default to true for convenience
}

/// <summary>
/// Update location request (Admin only)
/// </summary>
public class UpdateLocationRequest
{
    public string? Name { get; set; }
    public string? Address { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public int? RadiusMeters { get; set; }
    public bool? IsActive { get; set; }
}

#endregion

#region Shift DTOs

/// <summary>
/// Shift DTO
/// </summary>
public class ShiftDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public int GracePeriodMinutes { get; set; }
    public int EarlyDepartureThresholdMinutes { get; set; }
    public bool IsOvernight { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Create shift request (Admin only)
/// </summary>
public class CreateShiftRequest
{
    public string Name { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty; // Format: HH:mm
    public string EndTime { get; set; } = string.Empty;   // Format: HH:mm
    public int? GracePeriodMinutes { get; set; }
    public int? EarlyDepartureThresholdMinutes { get; set; }
    public bool? IsOvernight { get; set; }
}

/// <summary>
/// Update shift request (Admin only)
/// </summary>
public class UpdateShiftRequest
{
    public string? Name { get; set; }
    public string? StartTime { get; set; }
    public string? EndTime { get; set; }
    public int? GracePeriodMinutes { get; set; }
    public int? EarlyDepartureThresholdMinutes { get; set; }
    public bool? IsOvernight { get; set; }
    public bool? IsActive { get; set; }
}

/// <summary>
/// Assign shift to employee request
/// </summary>
public class AssignShiftRequest
{
    public Guid ShiftId { get; set; }
    public DateTime? EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
}

/// <summary>
/// Assign location to employee request
/// </summary>
public class AssignLocationRequest
{
    public Guid LocationId { get; set; }
}

#endregion

#region Department DTOs

/// <summary>
/// Department DTO
/// </summary>
public class DepartmentDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

/// <summary>
/// Create department request (Admin only)
/// </summary>
public class CreateDepartmentRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
}

#endregion

#region Employee Management DTOs

/// <summary>
/// Create employee request (Admin only)
/// </summary>
public class CreateEmployeeRequest
{
    public string? EmployeeCode { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Password { get; set; } = string.Empty;
    public string Role { get; set; } = "Employee"; // Employee, Manager, HR, Admin
    public Guid? DepartmentId { get; set; }
}

#endregion

#region Attendance DTOs

/// <summary>
/// Attendance list item for admin
/// </summary>
public class AttendanceListItemDto
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public DateTime? ClockInTime { get; set; }
    public DateTime? ClockOutTime { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsLate { get; set; }
    public int LateMinutes { get; set; }
    public bool IsEarlyDeparture { get; set; }
    public double? TotalHoursWorked { get; set; }
}

/// <summary>
/// Attendance report DTO
/// </summary>
public class AttendanceReportDto
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int TotalDays { get; set; }
    public int TotalEmployees { get; set; }
    public int TotalPresent { get; set; }
    public int TotalAbsent { get; set; }
    public int TotalLate { get; set; }
    public List<EmployeeAttendanceReportDto> EmployeeReports { get; set; } = new();
}

/// <summary>
/// Employee attendance report DTO
/// </summary>
public class EmployeeAttendanceReportDto
{
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string EmployeeCode { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public int TotalPresent { get; set; }
    public int TotalAbsent { get; set; }
    public int TotalLate { get; set; }
    public int TotalEarlyDeparture { get; set; }
    public double TotalHoursWorked { get; set; }
}

#endregion

#region Security DTOs

/// <summary>
/// Security alert list item for admin
/// </summary>
public class SecurityAlertListItemDto
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string AlertType { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsResolved { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? ResolvedBy { get; set; }
}

/// <summary>
/// Rejection list item for admin
/// </summary>
public class RejectionListItemDto
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public DateTime AttemptTime { get; set; }
    public string AttemptType { get; set; } = string.Empty;
    public string RejectionCode { get; set; } = string.Empty;
    public string RejectionMessage { get; set; } = string.Empty;
    public bool MockLocationDetected { get; set; }
    public bool EmulatorDetected { get; set; }
    public bool RootDetected { get; set; }
    public bool VpnDetected { get; set; }
}

/// <summary>
/// Unbind device request
/// </summary>
public class UnbindDeviceRequest
{
    public string Reason { get; set; } = string.Empty;
}

/// <summary>
/// Resolve alert request
/// </summary>
public class ResolveAlertRequest
{
    public string Resolution { get; set; } = string.Empty;
}

#endregion
