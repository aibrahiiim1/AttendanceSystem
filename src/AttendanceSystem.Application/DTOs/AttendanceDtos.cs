namespace AttendanceSystem.Application.DTOs.Attendance;

/// <summary>
/// Clock in request from mobile app
/// </summary>
public class ClockInRequest
{
    public string DeviceId { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double Accuracy { get; set; }
    public SecurityChecksDto SecurityChecks { get; set; } = new();
}

/// <summary>
/// Clock in response
/// </summary>
public class ClockInResponse
{
    public bool Success { get; set; }
    public Guid? AttendanceId { get; set; }
    public DateTime? ClockInTime { get; set; }
    public LocationDto? Location { get; set; }
    public bool IsLate { get; set; }
    public int LateMinutes { get; set; }
    public string? Message { get; set; }
    public string? RejectionCode { get; set; }
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Clock out request from mobile app
/// </summary>
public class ClockOutRequest
{
    public string DeviceId { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double Accuracy { get; set; }
    public SecurityChecksDto SecurityChecks { get; set; } = new();
}

/// <summary>
/// Clock out response
/// </summary>
public class ClockOutResponse
{
    public bool Success { get; set; }
    public Guid? AttendanceId { get; set; }
    public DateTime? ClockOutTime { get; set; }
    public double? TotalHoursWorked { get; set; }
    public LocationDto? Location { get; set; }
    public bool IsEarlyDeparture { get; set; }
    public int EarlyDepartureMinutes { get; set; }
    public string? Message { get; set; }
    public string? RejectionCode { get; set; }
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Security checks from mobile app
/// </summary>
public class SecurityChecksDto
{
    public bool IsMockLocationEnabled { get; set; }
    public bool IsEmulator { get; set; }
    public bool IsRooted { get; set; }
    public bool IsVpnActive { get; set; }
    public bool IsDeveloperOptionsEnabled { get; set; }
    public bool IsUsbDebuggingEnabled { get; set; }
}

/// <summary>
/// Current attendance status
/// </summary>
public class AttendanceStatusResponse
{
    public DateTime Date { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? ClockInTime { get; set; }
    public DateTime? ClockOutTime { get; set; }
    public double? TotalHoursWorked { get; set; }
    public BasicShiftDto? Shift { get; set; }
    public List<LocationDto> AssignedLocations { get; set; } = new();
}

/// <summary>
/// Location information
/// </summary>
public class LocationDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int RadiusMeters { get; set; }
}

/// <summary>
/// Basic shift information for attendance status
/// </summary>
public class BasicShiftDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public int GracePeriodMinutes { get; set; }
}

/// <summary>
/// Attendance history item
/// </summary>
public class AttendanceHistoryItemDto
{
    public Guid Id { get; set; }
    public DateTime Date { get; set; }
    public DateTime? ClockInTime { get; set; }
    public DateTime? ClockOutTime { get; set; }
    public double? TotalHoursWorked { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsLate { get; set; }
    public int LateMinutes { get; set; }
    public bool IsEarlyDeparture { get; set; }
    public int EarlyDepartureMinutes { get; set; }
    public string? ClockInLocation { get; set; }
    public string? ClockOutLocation { get; set; }
}

/// <summary>
/// Paginated attendance history response
/// </summary>
public class AttendanceHistoryResponse
{
    public List<AttendanceHistoryItemDto> Items { get; set; } = new();
    public PaginationDto Pagination { get; set; } = new();
}

/// <summary>
/// Pagination information
/// </summary>
public class PaginationDto
{
    public int CurrentPage { get; set; }
    public int PageSize { get; set; }
    public int TotalItems { get; set; }
    public int TotalPages { get; set; }
    public bool HasNextPage { get; set; }
    public bool HasPreviousPage { get; set; }
}
