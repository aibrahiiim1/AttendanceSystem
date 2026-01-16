using AttendanceSystem.Application.DTOs.Attendance;
using AttendanceSystem.Application.Interfaces.Repositories;
using AttendanceSystem.Application.Interfaces.Services;
using AttendanceSystem.Domain.Entities;
using AttendanceSystem.Domain.Enums;

namespace AttendanceSystem.Application.Services;

/// <summary>
/// Attendance service implementation with schedule-based calculations
/// </summary>
public class AttendanceService : IAttendanceService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IGeofenceService _geofenceService;
    private readonly IDeviceService _deviceService;
    private readonly ISecurityValidationService _securityService;
    private readonly IAuditService _auditService;

    public AttendanceService(
        IUnitOfWork unitOfWork,
        IGeofenceService geofenceService,
        IDeviceService deviceService,
        ISecurityValidationService securityService,
        IAuditService auditService)
    {
        _unitOfWork = unitOfWork;
        _geofenceService = geofenceService;
        _deviceService = deviceService;
        _securityService = securityService;
        _auditService = auditService;
    }

    public async Task<ClockInResponse> ClockInAsync(Guid employeeId, ClockInRequest request, string ipAddress)
    {
        try
        {
            // Step 1: Validate device
            var deviceResult = await _deviceService.ValidateDeviceAsync(request.DeviceId, employeeId);
            if (!deviceResult.IsValid)
            {
                await RecordRejectionAsync(employeeId, "ClockIn", request, deviceResult.RejectionCode!.Value,
                    deviceResult.Message!, ipAddress);
                return new ClockInResponse
                {
                    Success = false,
                    RejectionCode = deviceResult.RejectionCode.ToString(),
                    ErrorMessage = deviceResult.Message
                };
            }

            // Step 2: Validate security checks
            var securityResult = await _securityService.ValidateSecurityChecksAsync(employeeId, request.SecurityChecks, ipAddress);
            if (!securityResult.IsValid)
            {
                await RecordRejectionAsync(employeeId, "ClockIn", request, securityResult.RejectionCode!.Value,
                    securityResult.Message!, ipAddress);
                return new ClockInResponse
                {
                    Success = false,
                    RejectionCode = securityResult.RejectionCode.ToString(),
                    ErrorMessage = securityResult.Message
                };
            }

            // Step 3: Validate location accuracy
            if (request.Accuracy > 50)
            {
                await RecordRejectionAsync(employeeId, "ClockIn", request, RejectionCode.LowAccuracy,
                    $"GPS accuracy is too low ({request.Accuracy}m). Please move to an area with better signal.", ipAddress);
                return new ClockInResponse
                {
                    Success = false,
                    RejectionCode = RejectionCode.LowAccuracy.ToString(),
                    ErrorMessage = "GPS accuracy is too low. Please move to an area with better signal."
                };
            }

            // Step 4: Validate geofence
            var geofenceResult = await _geofenceService.ValidateLocationAsync(employeeId, request.Latitude, request.Longitude, request.Accuracy);
            if (!geofenceResult.IsWithinGeofence)
            {
                await RecordRejectionAsync(employeeId, "ClockIn", request, RejectionCode.OutsideGeofence,
                    geofenceResult.RejectionReason!, ipAddress);
                return new ClockInResponse
                {
                    Success = false,
                    RejectionCode = RejectionCode.OutsideGeofence.ToString(),
                    ErrorMessage = geofenceResult.RejectionReason
                };
            }

            // Step 4.5: NEW - Validate employee is at their ASSIGNED location (if they have assigned locations)
            var assignedLocationCheck = await ValidateEmployeeAssignedLocationAsync(
                employeeId, geofenceResult.MatchedLocation?.Id, request, ipAddress);
            if (!assignedLocationCheck.IsValid)
            {
                return new ClockInResponse
                {
                    Success = false,
                    RejectionCode = assignedLocationCheck.RejectionCode,
                    ErrorMessage = assignedLocationCheck.Message
                };
            }

            // Step 5: Check for existing attendance today
            var existingAttendance = await _unitOfWork.AttendanceLogs.GetTodayAttendanceAsync(employeeId);
            if (existingAttendance != null && existingAttendance.ClockInTime.HasValue)
            {
                return new ClockInResponse
                {
                    Success = false,
                    RejectionCode = RejectionCode.AlreadyClockedIn.ToString(),
                    ErrorMessage = "You have already clocked in today."
                };
            }

            // Step 6: Get employee's schedule for today
            var now = DateTime.UtcNow;
            var today = DateTime.Today;
            var scheduleInfo = await GetEmployeeScheduleInfoAsync(employeeId, today);

            // Calculate late arrival based on schedule
            var isLate = false;
            var lateMinutes = 0;
            var graceApplied = false;

            if (scheduleInfo.HasSchedule && scheduleInfo.IsWorkDay && scheduleInfo.ScheduledStartTime.HasValue)
            {
                var scheduledStart = today.Add(scheduleInfo.ScheduledStartTime.Value);

                if (now > scheduledStart)
                {
                    var minutesLate = (int)(now - scheduledStart).TotalMinutes;

                    // Check if grace is enabled
                    if (scheduleInfo.GraceEnabled && minutesLate <= scheduleInfo.GraceMinutes)
                    {
                        // Within grace period - not considered late
                        graceApplied = true;
                        lateMinutes = 0;
                    }
                    else
                    {
                        isLate = true;
                        lateMinutes = minutesLate;
                    }
                }
            }

            // Step 7: Create attendance record
            var attendance = existingAttendance ?? new AttendanceLog
            {
                Id = Guid.NewGuid(),
                EmployeeId = employeeId,
                AttendanceDate = today,
                CreatedAt = DateTime.UtcNow
            };

            // Set schedule reference
            attendance.WorkScheduleId = scheduleInfo.WorkScheduleId;
            attendance.ShiftId = scheduleInfo.ShiftId;
            attendance.ScheduledStartTime = scheduleInfo.ScheduledStartTime;
            attendance.ScheduledEndTime = scheduleInfo.ScheduledEndTime;
            attendance.ScheduledMinutes = scheduleInfo.ScheduledMinutes;
            attendance.BreakMinutesAllowed = scheduleInfo.BreakMinutes;

            // Set clock in details
            attendance.ClockInTime = now;
            attendance.ClockInLatitude = (decimal)request.Latitude;
            attendance.ClockInLongitude = (decimal)request.Longitude;
            attendance.ClockInAccuracy = request.Accuracy;
            attendance.ClockInLocationId = geofenceResult.MatchedLocation?.Id;
            attendance.ClockInDeviceId = request.DeviceId;
            attendance.ClockInIpAddress = ipAddress;
            attendance.Status = AttendanceStatus.ClockedIn;

            // Set late tracking
            attendance.IsLate = isLate;
            attendance.LateMinutes = lateMinutes;
            attendance.GraceApplied = graceApplied;
            attendance.ModifiedAt = DateTime.UtcNow;

            if (existingAttendance == null)
            {
                await _unitOfWork.AttendanceLogs.AddAsync(attendance);
            }
            else
            {
                await _unitOfWork.AttendanceLogs.UpdateAsync(attendance);
            }

            await _unitOfWork.SaveChangesAsync();

            // Audit log
            await _auditService.LogAsync(employeeId, null, AuditAction.ClockIn,
                "AttendanceLog", attendance.Id.ToString(), ipAddress: ipAddress);

            // Build response message
            var message = "Clock in successful.";
            if (graceApplied)
            {
                message = "Clock in successful (within grace period).";
            }
            else if (isLate)
            {
                message = $"Clock in successful. You are {lateMinutes} minutes late.";
            }

            return new ClockInResponse
            {
                Success = true,
                AttendanceId = attendance.Id,
                ClockInTime = attendance.ClockInTime,
                Location = geofenceResult.MatchedLocation != null ? new LocationDto
                {
                    Id = geofenceResult.MatchedLocation.Id,
                    Name = geofenceResult.MatchedLocation.Name
                } : null,
                IsLate = isLate,
                LateMinutes = lateMinutes,
                Message = message
            };
        }
        catch (Exception ex)
        {
            return new ClockInResponse
            {
                Success = false,
                ErrorMessage = "An error occurred while processing your request."
            };
        }
    }

    public async Task<ClockOutResponse> ClockOutAsync(Guid employeeId, ClockOutRequest request, string ipAddress)
    {
        try
        {
            // Step 1: Validate device
            var deviceResult = await _deviceService.ValidateDeviceAsync(request.DeviceId, employeeId);
            if (!deviceResult.IsValid)
            {
                return new ClockOutResponse
                {
                    Success = false,
                    RejectionCode = deviceResult.RejectionCode.ToString(),
                    ErrorMessage = deviceResult.Message
                };
            }

            // Step 2: Validate security checks
            var securityResult = await _securityService.ValidateSecurityChecksAsync(employeeId, request.SecurityChecks, ipAddress);
            if (!securityResult.IsValid)
            {
                return new ClockOutResponse
                {
                    Success = false,
                    RejectionCode = securityResult.RejectionCode.ToString(),
                    ErrorMessage = securityResult.Message
                };
            }

            // Step 3: Validate geofence
            var geofenceResult = await _geofenceService.ValidateLocationAsync(employeeId, request.Latitude, request.Longitude, request.Accuracy);
            if (!geofenceResult.IsWithinGeofence)
            {
                return new ClockOutResponse
                {
                    Success = false,
                    RejectionCode = RejectionCode.OutsideGeofence.ToString(),
                    ErrorMessage = geofenceResult.RejectionReason
                };
            }

            // Step 3.5: NEW - Validate employee is at their ASSIGNED location (if they have assigned locations)
            var assignedLocationCheck = await ValidateEmployeeAssignedLocationAsync(
                employeeId, geofenceResult.MatchedLocation?.Id,
                new ClockInRequest { Latitude = request.Latitude, Longitude = request.Longitude, Accuracy = request.Accuracy, DeviceId = request.DeviceId, SecurityChecks = request.SecurityChecks },
                ipAddress, isClockOut: true);
            if (!assignedLocationCheck.IsValid)
            {
                return new ClockOutResponse
                {
                    Success = false,
                    RejectionCode = assignedLocationCheck.RejectionCode,
                    ErrorMessage = assignedLocationCheck.Message
                };
            }

            // Step 4: Check for existing attendance
            var attendance = await _unitOfWork.AttendanceLogs.GetTodayAttendanceAsync(employeeId);
            if (attendance == null || !attendance.ClockInTime.HasValue)
            {
                return new ClockOutResponse
                {
                    Success = false,
                    RejectionCode = RejectionCode.NotClockedIn.ToString(),
                    ErrorMessage = "You have not clocked in today."
                };
            }

            if (attendance.ClockOutTime.HasValue)
            {
                return new ClockOutResponse
                {
                    Success = false,
                    RejectionCode = RejectionCode.AlreadyClockedOut.ToString(),
                    ErrorMessage = "You have already clocked out today."
                };
            }

            // Step 5: Get schedule info and calculate
            var now = DateTime.UtcNow;
            var today = DateTime.Today;
            var scheduleInfo = await GetEmployeeScheduleInfoAsync(employeeId, today);

            // Calculate early departure
            var isEarlyDeparture = false;
            var earlyDepartureMinutes = 0;

            if (scheduleInfo.HasSchedule && scheduleInfo.IsWorkDay && scheduleInfo.ScheduledEndTime.HasValue)
            {
                var scheduledEnd = scheduleInfo.IsOvernight
                    ? today.AddDays(1).Add(scheduleInfo.ScheduledEndTime.Value)
                    : today.Add(scheduleInfo.ScheduledEndTime.Value);

                if (scheduleInfo.EarlyDepartureTrackingEnabled && now < scheduledEnd)
                {
                    var minutesEarly = (int)(scheduledEnd - now).TotalMinutes;
                    if (minutesEarly >= scheduleInfo.EarlyDepartureThresholdMinutes)
                    {
                        isEarlyDeparture = true;
                        earlyDepartureMinutes = minutesEarly;
                    }
                }
            }

            // Calculate overtime
            var hasOvertime = false;
            var overtimeMinutes = 0;
            var overtimeRate = 1.5m;
            var isDoubleOvertime = false;

            var actualMinutes = (int)(now - attendance.ClockInTime!.Value).TotalMinutes;
            var breakMinutes = attendance.BreakMinutesAllowed;
            var workMinutes = actualMinutes - breakMinutes;

            if (scheduleInfo.HasSchedule && scheduleInfo.OvertimeEnabled && scheduleInfo.ScheduledMinutes > 0)
            {
                if (workMinutes > scheduleInfo.ScheduledMinutes)
                {
                    var extraMinutes = workMinutes - scheduleInfo.ScheduledMinutes;

                    if (extraMinutes >= scheduleInfo.MinimumOvertimeMinutes)
                    {
                        hasOvertime = true;
                        overtimeMinutes = Math.Min(extraMinutes, scheduleInfo.MaxOvertimeMinutesPerDay);
                        overtimeRate = scheduleInfo.OvertimeRateMultiplier;

                        // Check if weekend/holiday for double overtime
                        if (today.DayOfWeek == DayOfWeek.Saturday || today.DayOfWeek == DayOfWeek.Sunday)
                        {
                            isDoubleOvertime = true;
                            overtimeRate = scheduleInfo.DoubleOvertimeRateMultiplier;
                        }
                    }
                }
            }

            // Calculate regular and paid minutes
            var regularMinutes = hasOvertime
                ? scheduleInfo.ScheduledMinutes
                : Math.Min(workMinutes, scheduleInfo.ScheduledMinutes > 0 ? scheduleInfo.ScheduledMinutes : workMinutes);

            var paidMinutes = regularMinutes + (int)(overtimeMinutes * overtimeRate);

            // Step 6: Update attendance record
            attendance.ClockOutTime = now;
            attendance.ClockOutLatitude = (decimal)request.Latitude;
            attendance.ClockOutLongitude = (decimal)request.Longitude;
            attendance.ClockOutAccuracy = request.Accuracy;
            attendance.ClockOutLocationId = geofenceResult.MatchedLocation?.Id;
            attendance.ClockOutDeviceId = request.DeviceId;
            attendance.ClockOutIpAddress = ipAddress;
            attendance.Status = AttendanceStatus.ClockedOut;

            // Early departure
            attendance.IsEarlyDeparture = isEarlyDeparture;
            attendance.EarlyDepartureMinutes = earlyDepartureMinutes;

            // Overtime
            attendance.HasOvertime = hasOvertime;
            attendance.OvertimeMinutes = overtimeMinutes;
            attendance.OvertimeRate = overtimeRate;
            attendance.IsDoubleOvertime = isDoubleOvertime;

            // Work hours
            attendance.ActualMinutes = actualMinutes;
            attendance.BreakMinutesTaken = breakMinutes;
            attendance.RegularMinutes = regularMinutes;
            attendance.PaidMinutes = paidMinutes;

            attendance.ModifiedAt = DateTime.UtcNow;

            await _unitOfWork.AttendanceLogs.UpdateAsync(attendance);
            await _unitOfWork.SaveChangesAsync();

            // Audit log
            await _auditService.LogAsync(employeeId, null, AuditAction.ClockOut,
                "AttendanceLog", attendance.Id.ToString(), ipAddress: ipAddress);

            // Build response message
            var totalHours = attendance.TotalHoursWorked ?? 0;
            var message = $"Clock out successful. You worked {totalHours:F1} hours today.";

            if (hasOvertime)
            {
                var otHours = overtimeMinutes / 60.0;
                message += $" Overtime: {otHours:F1} hours at {overtimeRate}x rate.";
            }

            if (isEarlyDeparture)
            {
                message = $"Clock out successful. You left {earlyDepartureMinutes} minutes early. Total: {totalHours:F1} hours.";
            }

            return new ClockOutResponse
            {
                Success = true,
                AttendanceId = attendance.Id,
                ClockOutTime = attendance.ClockOutTime,
                TotalHoursWorked = totalHours,
                Location = geofenceResult.MatchedLocation != null ? new LocationDto
                {
                    Id = geofenceResult.MatchedLocation.Id,
                    Name = geofenceResult.MatchedLocation.Name
                } : null,
                IsEarlyDeparture = isEarlyDeparture,
                EarlyDepartureMinutes = earlyDepartureMinutes,
                Message = message
            };
        }
        catch (Exception ex)
        {
            return new ClockOutResponse
            {
                Success = false,
                ErrorMessage = "An error occurred while processing your request."
            };
        }
    }

    public async Task<AttendanceStatusResponse> GetStatusAsync(Guid employeeId)
    {
        var today = DateTime.Today;
        var attendance = await _unitOfWork.AttendanceLogs.GetTodayAttendanceAsync(employeeId);
        var scheduleInfo = await GetEmployeeScheduleInfoAsync(employeeId, today);
        var locations = await _unitOfWork.CompanyLocations.GetEmployeeLocationsAsync(employeeId);

        var status = "NOT_CLOCKED_IN";
        if (attendance != null)
        {
            if (attendance.ClockOutTime.HasValue)
                status = "CLOCKED_OUT";
            else if (attendance.ClockInTime.HasValue)
                status = "CLOCKED_IN";
        }

        return new AttendanceStatusResponse
        {
            Date = today,
            Status = status,
            ClockInTime = attendance?.ClockInTime,
            ClockOutTime = attendance?.ClockOutTime,
            TotalHoursWorked = attendance?.TotalHoursWorked,
            Shift = scheduleInfo.ShiftId.HasValue ? new BasicShiftDto
            {
                Id = scheduleInfo.ShiftId.Value,
                Name = scheduleInfo.ShiftName ?? "",
                StartTime = scheduleInfo.ScheduledStartTime?.ToString(@"hh\:mm") ?? "",
                EndTime = scheduleInfo.ScheduledEndTime?.ToString(@"hh\:mm") ?? "",
                GracePeriodMinutes = scheduleInfo.GraceMinutes
            } : null,
            AssignedLocations = locations.Select(l => new LocationDto
            {
                Id = l.Id,
                Name = l.Name,
                Address = l.Address,
                Latitude = l.Latitude,
                Longitude = l.Longitude,
                RadiusMeters = l.RadiusMeters
            }).ToList()
        };
    }

    public async Task<AttendanceHistoryResponse> GetHistoryAsync(Guid employeeId, DateTime? fromDate, DateTime? toDate, int page, int pageSize)
    {
        var from = fromDate ?? DateTime.Today.AddMonths(-1);
        var to = toDate ?? DateTime.Today;

        var history = await _unitOfWork.AttendanceLogs.GetHistoryAsync(employeeId, from, to, page, pageSize);
        var totalCount = await _unitOfWork.AttendanceLogs.GetTotalCountAsync(employeeId, from, to);
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return new AttendanceHistoryResponse
        {
            Items = history.Select(a => new AttendanceHistoryItemDto
            {
                Id = a.Id,
                Date = a.AttendanceDate,
                ClockInTime = a.ClockInTime,
                ClockOutTime = a.ClockOutTime,
                TotalHoursWorked = a.TotalHoursWorked,
                Status = a.Status.ToString(),
                IsLate = a.IsLate,
                LateMinutes = a.LateMinutes,
                IsEarlyDeparture = a.IsEarlyDeparture,
                EarlyDepartureMinutes = a.EarlyDepartureMinutes,
                ClockInLocation = a.ClockInLocation?.Name,
                ClockOutLocation = a.ClockOutLocation?.Name
            }).ToList(),
            Pagination = new PaginationDto
            {
                CurrentPage = page,
                PageSize = pageSize,
                TotalItems = totalCount,
                TotalPages = totalPages,
                HasNextPage = page < totalPages,
                HasPreviousPage = page > 1
            }
        };
    }

    public async Task<List<LocationDto>> GetEmployeeLocationsAsync(Guid employeeId)
    {
        var locations = await _unitOfWork.CompanyLocations.GetEmployeeLocationsAsync(employeeId);
        return locations.Select(l => new LocationDto
        {
            Id = l.Id,
            Name = l.Name,
            Address = l.Address,
            Latitude = l.Latitude,
            Longitude = l.Longitude,
            RadiusMeters = l.RadiusMeters
        }).ToList();
    }

    #region Private Helpers

    /// <summary>
    /// NEW: Validates that employee is at one of their ASSIGNED locations.
    /// If employee has no assigned locations, they can clock in/out from ANY company location.
    /// If employee has assigned locations, they can ONLY clock in/out from those locations.
    /// </summary>
    private async Task<(bool IsValid, string? RejectionCode, string? Message)> ValidateEmployeeAssignedLocationAsync(
        Guid employeeId,
        Guid? matchedLocationId,
        ClockInRequest request,
        string ipAddress,
        bool isClockOut = false)
    {
        // Get employee's assigned locations
        var assignedLocations = await _unitOfWork.CompanyLocations.GetEmployeeLocationsAsync(employeeId);

        // If no assigned locations, employee can use ANY company location (current behavior)
        if (!assignedLocations.Any())
        {
            return (true, null, null);
        }

        // If matched location is null (shouldn't happen after geofence check passed)
        if (!matchedLocationId.HasValue)
        {
            return (false, "LOCATION_NOT_ALLOWED", "Unable to determine your location.");
        }

        // Check if the matched location is one of the assigned locations
        var isAtAssignedLocation = assignedLocations.Any(loc => loc.Id == matchedLocationId.Value);

        if (!isAtAssignedLocation)
        {
            // Get the names of assigned locations for the error message
            var assignedNames = string.Join(", ", assignedLocations.Select(l => l.Name));
            var action = isClockOut ? "clock out" : "clock in";

            // Record rejection
            await RecordRejectionAsync(employeeId, isClockOut ? "ClockOut" : "ClockIn", request,
                RejectionCode.LocationNotAllowed,
                $"You are not at your assigned location. You can only {action} from: {assignedNames}",
                ipAddress);

            return (
                false,
                "LOCATION_NOT_ALLOWED",
                $"You can only {action} from your assigned location(s): {assignedNames}"
            );
        }

        return (true, null, null);
    }

    private async Task<ScheduleInfo> GetEmployeeScheduleInfoAsync(Guid employeeId, DateTime date)
    {
        var result = new ScheduleInfo();

        // Try to get schedule assignment
        var assignment = await _unitOfWork.EmployeeScheduleAssignments.GetAssignmentForDateAsync(employeeId, date);

        if (assignment?.WorkSchedule == null)
        {
            // Fallback to legacy shift system
            var shift = await _unitOfWork.Shifts.GetCurrentShiftAsync(employeeId);
            if (shift != null)
            {
                result.HasSchedule = true;
                result.IsWorkDay = true;
                result.ShiftId = shift.Id;
                result.ShiftName = shift.Name;
                result.ScheduledStartTime = shift.StartTime;
                result.ScheduledEndTime = shift.EndTime;
                result.ScheduledMinutes = shift.WorkingMinutes;
                result.IsOvernight = shift.IsOvernight;
                result.BreakMinutes = shift.BreakDurationMinutes;
                result.GraceEnabled = shift.GraceEnabled;
                result.GraceMinutes = shift.GracePeriodMinutes;
                result.EarlyDepartureTrackingEnabled = shift.EarlyDepartureTrackingEnabled;
                result.EarlyDepartureThresholdMinutes = shift.EarlyDepartureThresholdMinutes;
                result.OvertimeEnabled = shift.OvertimeEnabled;
                result.MinimumOvertimeMinutes = shift.MinimumOvertimeMinutes;
                result.MaxOvertimeMinutesPerDay = shift.MaxOvertimeMinutesPerDay;
                result.OvertimeRateMultiplier = shift.OvertimeRateMultiplier;
                result.DoubleOvertimeRateMultiplier = shift.DoubleOvertimeRateMultiplier;
            }
            return result;
        }

        var schedule = assignment.WorkSchedule;
        var dayOfWeek = (int)date.DayOfWeek;
        var daySchedule = schedule.ScheduleDays.FirstOrDefault(d => d.DayOfWeek == dayOfWeek);

        result.HasSchedule = true;
        result.WorkScheduleId = schedule.Id;
        result.WorkScheduleName = schedule.Name;
        result.IsWorkDay = daySchedule?.IsWorkDay ?? false;

        if (daySchedule?.Shift != null)
        {
            var shift = daySchedule.Shift;

            result.ShiftId = shift.Id;
            result.ShiftName = shift.Name;
            result.ScheduledStartTime = daySchedule.CustomStartTime ?? shift.StartTime;
            result.ScheduledEndTime = daySchedule.CustomEndTime ?? shift.EndTime;
            result.ScheduledMinutes = shift.WorkingMinutes;
            result.IsOvernight = shift.IsOvernight;
            result.BreakMinutes = shift.BreakDurationMinutes;

            // Grace settings (day override > schedule default > shift default)
            result.GraceEnabled = daySchedule.GraceEnabled ?? schedule.DefaultGraceEnabled;
            result.GraceMinutes = daySchedule.GraceMinutes ?? schedule.DefaultGraceMinutes;

            // Early departure
            result.EarlyDepartureTrackingEnabled = shift.EarlyDepartureTrackingEnabled;
            result.EarlyDepartureThresholdMinutes = shift.EarlyDepartureThresholdMinutes;

            // Overtime settings (day override > schedule default > shift default)
            result.OvertimeEnabled = daySchedule.OvertimeEnabled ?? schedule.DefaultOvertimeEnabled;
            result.MinimumOvertimeMinutes = shift.MinimumOvertimeMinutes;
            result.MaxOvertimeMinutesPerDay = shift.MaxOvertimeMinutesPerDay;
            result.OvertimeRateMultiplier = shift.OvertimeRateMultiplier;
            result.DoubleOvertimeRateMultiplier = shift.DoubleOvertimeRateMultiplier;
        }

        return result;
    }

    private async Task RecordRejectionAsync(Guid employeeId, string attemptType, ClockInRequest request,
        RejectionCode code, string message, string ipAddress)
    {
        var rejection = new AttendanceRejection
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            AttemptTime = DateTime.UtcNow,
            AttemptType = attemptType,
            Latitude = (decimal)request.Latitude,
            Longitude = (decimal)request.Longitude,
            Accuracy = request.Accuracy,
            RejectionCode = code,
            RejectionMessage = message,
            MockLocationDetected = request.SecurityChecks.IsMockLocationEnabled,
            EmulatorDetected = request.SecurityChecks.IsEmulator,
            RootDetected = request.SecurityChecks.IsRooted,
            VpnDetected = request.SecurityChecks.IsVpnActive,
            DeveloperOptionsEnabled = request.SecurityChecks.IsDeveloperOptionsEnabled,
            UsbDebuggingEnabled = request.SecurityChecks.IsUsbDebuggingEnabled,
            DeviceId = request.DeviceId,
            IpAddress = ipAddress,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.AttendanceRejections.AddAsync(rejection);
        await _unitOfWork.SaveChangesAsync();
    }

    #endregion
}

/// <summary>
/// Helper class for schedule information
/// </summary>
internal class ScheduleInfo
{
    public bool HasSchedule { get; set; }
    public Guid? WorkScheduleId { get; set; }
    public string? WorkScheduleName { get; set; }
    public Guid? ShiftId { get; set; }
    public string? ShiftName { get; set; }
    public bool IsWorkDay { get; set; } = true;
    public TimeSpan? ScheduledStartTime { get; set; }
    public TimeSpan? ScheduledEndTime { get; set; }
    public int ScheduledMinutes { get; set; }
    public bool IsOvernight { get; set; }
    public int BreakMinutes { get; set; }

    // Grace settings
    public bool GraceEnabled { get; set; } = true;
    public int GraceMinutes { get; set; } = 15;

    // Early departure
    public bool EarlyDepartureTrackingEnabled { get; set; } = true;
    public int EarlyDepartureThresholdMinutes { get; set; } = 30;

    // Overtime settings
    public bool OvertimeEnabled { get; set; }
    public int MinimumOvertimeMinutes { get; set; } = 30;
    public int MaxOvertimeMinutesPerDay { get; set; } = 240;
    public decimal OvertimeRateMultiplier { get; set; } = 1.5m;
    public decimal DoubleOvertimeRateMultiplier { get; set; } = 2.0m;
}