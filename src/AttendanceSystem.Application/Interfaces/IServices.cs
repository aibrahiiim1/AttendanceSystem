using AttendanceSystem.Application.DTOs.Auth;
using AttendanceSystem.Application.DTOs.Attendance;
using AttendanceSystem.Application.DTOs.Schedule;
using AttendanceSystem.Domain.Entities;
using AttendanceSystem.Domain.Enums;

namespace AttendanceSystem.Application.Interfaces.Services;

/// <summary>
/// Authentication service interface
/// </summary>
public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, string ipAddress);
    Task<RefreshTokenResponse> RefreshTokenAsync(RefreshTokenRequest request, string ipAddress);
    Task LogoutAsync(string refreshToken, string ipAddress);
}

/// <summary>
/// Attendance service interface
/// </summary>
public interface IAttendanceService
{
    Task<ClockInResponse> ClockInAsync(Guid employeeId, ClockInRequest request, string ipAddress);
    Task<ClockOutResponse> ClockOutAsync(Guid employeeId, ClockOutRequest request, string ipAddress);
    Task<AttendanceStatusResponse> GetStatusAsync(Guid employeeId);
    Task<AttendanceHistoryResponse> GetHistoryAsync(Guid employeeId, DateTime? fromDate, DateTime? toDate, int page, int pageSize);
    Task<List<LocationDto>> GetEmployeeLocationsAsync(Guid employeeId);
}

/// <summary>
/// Schedule management service interface
/// </summary>
public interface IScheduleService
{
    // Shifts
    Task<DTOs.Schedule.ShiftDto?> GetShiftByIdAsync(Guid shiftId);
    Task<List<ShiftListItemDto>> GetShiftsByCompanyAsync(Guid companyId);
    Task<DTOs.Schedule.ShiftDto> CreateShiftAsync(Guid companyId, CreateShiftRequest request);
    Task<DTOs.Schedule.ShiftDto?> UpdateShiftAsync(Guid shiftId, UpdateShiftRequest request);
    
    // Work Schedules
    Task<WorkScheduleDto?> GetWorkScheduleByIdAsync(Guid scheduleId);
    Task<List<WorkScheduleListItemDto>> GetWorkSchedulesByCompanyAsync(Guid companyId);
    Task<WorkScheduleDto> CreateWorkScheduleAsync(Guid companyId, Guid createdByEmployeeId, CreateWorkScheduleRequest request);
    Task<WorkScheduleDto?> UpdateWorkScheduleAsync(Guid scheduleId, Guid modifiedByEmployeeId, UpdateWorkScheduleRequest request);
    
    // Schedule Assignments
    Task<EmployeeScheduleAssignmentDto> AssignScheduleAsync(Guid assignedByEmployeeId, AssignScheduleRequest request);
    Task<List<EmployeeScheduleAssignmentDto>> BulkAssignScheduleAsync(Guid assignedByEmployeeId, BulkAssignScheduleRequest request);
    Task<bool> TerminateAssignmentAsync(Guid assignmentId, Guid terminatedByEmployeeId, TerminateAssignmentRequest request);
    Task<List<EmployeeScheduleAssignmentDto>> GetEmployeeAssignmentsAsync(Guid employeeId);
    Task<List<EmployeeScheduleAssignmentDto>> GetScheduleAssignmentsAsync(Guid scheduleId);
    
    // Employee Schedule View
    Task<MyScheduleDto> GetEmployeeScheduleAsync(Guid employeeId);
    Task<TodayScheduleDto?> GetTodayScheduleAsync(Guid employeeId);
    
    // Attendance Calculation
    Task<AttendanceCalculationDto> CalculateAttendanceAsync(Guid employeeId, DateTime date, DateTime? clockIn, DateTime? clockOut);
}

/// <summary>
/// Geofence validation service interface
/// </summary>
public interface IGeofenceService
{
    Task<GeofenceValidationResult> ValidateLocationAsync(Guid employeeId, double latitude, double longitude, double accuracy);
    double CalculateDistance(double lat1, double lon1, double lat2, double lon2);
}

/// <summary>
/// Device validation service interface
/// </summary>
public interface IDeviceService
{
    Task<DeviceValidationResult> ValidateDeviceAsync(string deviceId, Guid employeeId);
    Task<DeviceBinding> BindDeviceAsync(Guid employeeId, string deviceId, DeviceInfoDto deviceInfo);
    Task UnbindDeviceAsync(Guid employeeId, string unboundBy, string reason);
}

/// <summary>
/// Security validation service interface
/// </summary>
public interface ISecurityValidationService
{
    Task<SecurityValidationResult> ValidateSecurityChecksAsync(Guid employeeId, SecurityChecksDto checks, string? ipAddress = null);
}

/// <summary>
/// Token service interface
/// </summary>
public interface ITokenService
{
    string GenerateAccessToken(Employee employee);
    string GenerateRefreshToken();
    string HashToken(string token);
    bool ValidateAccessToken(string token, out System.Security.Claims.ClaimsPrincipal? principal);
}

/// <summary>
/// Audit service interface
/// </summary>
public interface IAuditService
{
    Task LogAsync(Guid? employeeId, string? email, AuditAction action, string entityType, string? entityId = null, 
        object? oldValues = null, object? newValues = null, string? ipAddress = null, string? userAgent = null);
}

/// <summary>
/// Geofence validation result
/// </summary>
public class GeofenceValidationResult
{
    public bool IsWithinGeofence { get; set; }
    public CompanyLocation? MatchedLocation { get; set; }
    public double Distance { get; set; }
    public string? RejectionReason { get; set; }
}

/// <summary>
/// Device validation result
/// </summary>
public class DeviceValidationResult
{
    public bool IsValid { get; set; }
    public bool IsNewDevice { get; set; }
    public RejectionCode? RejectionCode { get; set; }
    public string? Message { get; set; }
}

/// <summary>
/// Security validation result
/// </summary>
public class SecurityValidationResult
{
    public bool IsValid { get; set; }
    public RejectionCode? RejectionCode { get; set; }
    public string? Message { get; set; }
}
