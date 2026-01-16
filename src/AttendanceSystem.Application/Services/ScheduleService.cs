using AttendanceSystem.Application.DTOs.Schedule;
using AttendanceSystem.Application.Interfaces.Repositories;
using AttendanceSystem.Application.Interfaces.Services;
using AttendanceSystem.Domain.Entities;

namespace AttendanceSystem.Application.Services;

/// <summary>
/// Service for managing work schedules and assignments
/// </summary>
public class ScheduleService : IScheduleService
{
    private readonly IUnitOfWork _unitOfWork;

    public ScheduleService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    #region Shifts

    public async Task<ShiftDto?> GetShiftByIdAsync(Guid shiftId)
    {
        var shift = await _unitOfWork.Shifts.GetByIdAsync(shiftId);
        if (shift == null) return null;
        return MapToShiftDto(shift);
    }

    public async Task<List<ShiftListItemDto>> GetShiftsByCompanyAsync(Guid companyId)
    {
        var shifts = await _unitOfWork.Shifts.GetByCompanyAsync(companyId);
        return shifts.Select(MapToShiftListItemDto).ToList();
    }

    public async Task<ShiftDto> CreateShiftAsync(Guid companyId, CreateShiftRequest request)
    {
        var shift = new Shift
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            Name = request.Name,
            Description = request.Description,
            StartTime = TimeSpan.Parse(request.StartTime),
            EndTime = TimeSpan.Parse(request.EndTime),
            IsOvernight = request.IsOvernight,
            BreakDurationMinutes = request.BreakDurationMinutes,
            IsBreakPaid = request.IsBreakPaid,
            IsFlexible = request.IsFlexible,
            CoreStartTime = string.IsNullOrEmpty(request.CoreStartTime) ? null : TimeSpan.Parse(request.CoreStartTime),
            CoreEndTime = string.IsNullOrEmpty(request.CoreEndTime) ? null : TimeSpan.Parse(request.CoreEndTime),
            FlexibleWindowMinutes = request.FlexibleWindowMinutes,
            GraceEnabled = request.GraceEnabled,
            GracePeriodMinutes = request.GracePeriodMinutes,
            EarlyDepartureTrackingEnabled = request.EarlyDepartureTrackingEnabled,
            EarlyDepartureThresholdMinutes = request.EarlyDepartureThresholdMinutes,
            OvertimeEnabled = request.OvertimeEnabled,
            MinimumOvertimeMinutes = request.MinimumOvertimeMinutes,
            OvertimeRateMultiplier = request.OvertimeRateMultiplier,
            DoubleOvertimeRateMultiplier = request.DoubleOvertimeRateMultiplier,
            MaxOvertimeMinutesPerDay = request.MaxOvertimeMinutesPerDay,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.Shifts.AddAsync(shift);
        await _unitOfWork.SaveChangesAsync();

        return MapToShiftDto(shift);
    }

    public async Task<ShiftDto?> UpdateShiftAsync(Guid shiftId, UpdateShiftRequest request)
    {
        var shift = await _unitOfWork.Shifts.GetByIdAsync(shiftId);
        if (shift == null) return null;

        shift.Name = request.Name;
        shift.Description = request.Description;
        shift.StartTime = TimeSpan.Parse(request.StartTime);
        shift.EndTime = TimeSpan.Parse(request.EndTime);
        shift.IsOvernight = request.IsOvernight;
        shift.BreakDurationMinutes = request.BreakDurationMinutes;
        shift.IsBreakPaid = request.IsBreakPaid;
        shift.IsFlexible = request.IsFlexible;
        shift.CoreStartTime = string.IsNullOrEmpty(request.CoreStartTime) ? null : TimeSpan.Parse(request.CoreStartTime);
        shift.CoreEndTime = string.IsNullOrEmpty(request.CoreEndTime) ? null : TimeSpan.Parse(request.CoreEndTime);
        shift.FlexibleWindowMinutes = request.FlexibleWindowMinutes;
        shift.GraceEnabled = request.GraceEnabled;
        shift.GracePeriodMinutes = request.GracePeriodMinutes;
        shift.EarlyDepartureTrackingEnabled = request.EarlyDepartureTrackingEnabled;
        shift.EarlyDepartureThresholdMinutes = request.EarlyDepartureThresholdMinutes;
        shift.OvertimeEnabled = request.OvertimeEnabled;
        shift.MinimumOvertimeMinutes = request.MinimumOvertimeMinutes;
        shift.OvertimeRateMultiplier = request.OvertimeRateMultiplier;
        shift.DoubleOvertimeRateMultiplier = request.DoubleOvertimeRateMultiplier;
        shift.MaxOvertimeMinutesPerDay = request.MaxOvertimeMinutesPerDay;
        shift.IsActive = request.IsActive;
        shift.ModifiedAt = DateTime.UtcNow;

        await _unitOfWork.Shifts.UpdateAsync(shift);
        await _unitOfWork.SaveChangesAsync();

        return MapToShiftDto(shift);
    }

    #endregion

    #region Work Schedules

    public async Task<WorkScheduleDto?> GetWorkScheduleByIdAsync(Guid scheduleId)
    {
        var schedule = await _unitOfWork.WorkSchedules.GetWithDaysAsync(scheduleId);
        if (schedule == null) return null;
        return await MapToWorkScheduleDto(schedule);
    }

    public async Task<List<WorkScheduleListItemDto>> GetWorkSchedulesByCompanyAsync(Guid companyId)
    {
        var schedules = await _unitOfWork.WorkSchedules.GetByCompanyAsync(companyId);
        var result = new List<WorkScheduleListItemDto>();
        
        foreach (var schedule in schedules)
        {
            var count = await _unitOfWork.WorkSchedules.GetAssignedEmployeesCountAsync(schedule.Id);
            result.Add(new WorkScheduleListItemDto
            {
                Id = schedule.Id,
                Name = schedule.Name,
                Code = schedule.Code,
                Type = schedule.Type.ToString(),
                WorkDaysPerWeek = schedule.WorkDaysPerWeek,
                WorkHoursPerWeek = schedule.WorkHoursPerWeek,
                AssignedEmployeesCount = count,
                IsActive = schedule.IsActive
            });
        }
        
        return result;
    }

    public async Task<WorkScheduleDto> CreateWorkScheduleAsync(Guid companyId, Guid createdByEmployeeId, CreateWorkScheduleRequest request)
    {
        var code = request.Code ?? GenerateScheduleCode(request.Name);
        
        var schedule = new WorkSchedule
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            Name = request.Name,
            Description = request.Description,
            Code = code,
            Type = Enum.Parse<ScheduleType>(request.Type),
            RotationDays = request.RotationDays,
            RotationStartDate = request.RotationStartDate,
            DefaultGraceEnabled = request.DefaultGraceEnabled,
            DefaultGraceMinutes = request.DefaultGraceMinutes,
            DefaultOvertimeEnabled = request.DefaultOvertimeEnabled,
            WorkDaysPerWeek = request.WorkDaysPerWeek,
            WorkHoursPerWeek = request.WorkHoursPerWeek,
            CreatedByEmployeeId = createdByEmployeeId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.WorkSchedules.AddAsync(schedule);

        // Add schedule days
        foreach (var dayRequest in request.Days)
        {
            var day = new WorkScheduleDay
            {
                Id = Guid.NewGuid(),
                WorkScheduleId = schedule.Id,
                DayOfWeek = dayRequest.DayOfWeek,
                ShiftId = dayRequest.ShiftId,
                IsWorkDay = dayRequest.IsWorkDay,
                CustomStartTime = string.IsNullOrEmpty(dayRequest.CustomStartTime) ? null : TimeSpan.Parse(dayRequest.CustomStartTime),
                CustomEndTime = string.IsNullOrEmpty(dayRequest.CustomEndTime) ? null : TimeSpan.Parse(dayRequest.CustomEndTime),
                GraceEnabled = dayRequest.GraceEnabled,
                GraceMinutes = dayRequest.GraceMinutes,
                OvertimeEnabled = dayRequest.OvertimeEnabled,
                DayType = Enum.Parse<WorkDayType>(dayRequest.DayType),
                Notes = dayRequest.Notes,
                CreatedAt = DateTime.UtcNow
            };
            await _unitOfWork.WorkScheduleDays.AddAsync(day);
        }

        await _unitOfWork.SaveChangesAsync();

        return await GetWorkScheduleByIdAsync(schedule.Id) ?? throw new Exception("Failed to retrieve created schedule");
    }

    public async Task<WorkScheduleDto?> UpdateWorkScheduleAsync(Guid scheduleId, Guid modifiedByEmployeeId, UpdateWorkScheduleRequest request)
    {
        var schedule = await _unitOfWork.WorkSchedules.GetWithDaysAsync(scheduleId);
        if (schedule == null) return null;

        schedule.Name = request.Name;
        schedule.Description = request.Description;
        schedule.Code = request.Code ?? schedule.Code;
        schedule.Type = Enum.Parse<ScheduleType>(request.Type);
        schedule.RotationDays = request.RotationDays;
        schedule.RotationStartDate = request.RotationStartDate;
        schedule.DefaultGraceEnabled = request.DefaultGraceEnabled;
        schedule.DefaultGraceMinutes = request.DefaultGraceMinutes;
        schedule.DefaultOvertimeEnabled = request.DefaultOvertimeEnabled;
        schedule.WorkDaysPerWeek = request.WorkDaysPerWeek;
        schedule.WorkHoursPerWeek = request.WorkHoursPerWeek;
        schedule.ModifiedByEmployeeId = modifiedByEmployeeId;
        schedule.IsActive = request.IsActive;
        schedule.ModifiedAt = DateTime.UtcNow;

        await _unitOfWork.WorkSchedules.UpdateAsync(schedule);

        // Delete existing days and add new ones
        await _unitOfWork.WorkScheduleDays.DeleteByScheduleAsync(scheduleId);

        foreach (var dayRequest in request.Days)
        {
            var day = new WorkScheduleDay
            {
                Id = Guid.NewGuid(),
                WorkScheduleId = schedule.Id,
                DayOfWeek = dayRequest.DayOfWeek,
                ShiftId = dayRequest.ShiftId,
                IsWorkDay = dayRequest.IsWorkDay,
                CustomStartTime = string.IsNullOrEmpty(dayRequest.CustomStartTime) ? null : TimeSpan.Parse(dayRequest.CustomStartTime),
                CustomEndTime = string.IsNullOrEmpty(dayRequest.CustomEndTime) ? null : TimeSpan.Parse(dayRequest.CustomEndTime),
                GraceEnabled = dayRequest.GraceEnabled,
                GraceMinutes = dayRequest.GraceMinutes,
                OvertimeEnabled = dayRequest.OvertimeEnabled,
                DayType = Enum.Parse<WorkDayType>(dayRequest.DayType),
                Notes = dayRequest.Notes,
                CreatedAt = DateTime.UtcNow
            };
            await _unitOfWork.WorkScheduleDays.AddAsync(day);
        }

        await _unitOfWork.SaveChangesAsync();

        return await GetWorkScheduleByIdAsync(schedule.Id);
    }

    #endregion

    #region Schedule Assignments

    public async Task<EmployeeScheduleAssignmentDto> AssignScheduleAsync(Guid assignedByEmployeeId, AssignScheduleRequest request)
    {
        var assignment = new EmployeeScheduleAssignment
        {
            Id = Guid.NewGuid(),
            EmployeeId = request.EmployeeId,
            WorkScheduleId = request.WorkScheduleId,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Priority = request.Priority,
            Reason = Enum.TryParse<AssignmentReason>(request.Reason, out var reason) ? reason : AssignmentReason.Other,
            Notes = request.Notes,
            AssignedByEmployeeId = assignedByEmployeeId,
            AssignedAt = DateTime.UtcNow,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.EmployeeScheduleAssignments.AddAsync(assignment);
        await _unitOfWork.SaveChangesAsync();

        return await GetAssignmentDtoAsync(assignment.Id) ?? throw new Exception("Failed to retrieve created assignment");
    }

    public async Task<List<EmployeeScheduleAssignmentDto>> BulkAssignScheduleAsync(Guid assignedByEmployeeId, BulkAssignScheduleRequest request)
    {
        var assignments = new List<EmployeeScheduleAssignmentDto>();

        foreach (var employeeId in request.EmployeeIds)
        {
            var assignment = new EmployeeScheduleAssignment
            {
                Id = Guid.NewGuid(),
                EmployeeId = employeeId,
                WorkScheduleId = request.WorkScheduleId,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                Priority = 0,
                Reason = Enum.TryParse<AssignmentReason>(request.Reason, out var reason) ? reason : AssignmentReason.Other,
                Notes = request.Notes,
                AssignedByEmployeeId = assignedByEmployeeId,
                AssignedAt = DateTime.UtcNow,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.EmployeeScheduleAssignments.AddAsync(assignment);
        }

        await _unitOfWork.SaveChangesAsync();

        // Return all assignments for the schedule
        var allAssignments = await _unitOfWork.EmployeeScheduleAssignments.GetByScheduleAsync(request.WorkScheduleId);
        return allAssignments.Select(MapToAssignmentDto).ToList();
    }

    public async Task<bool> TerminateAssignmentAsync(Guid assignmentId, Guid terminatedByEmployeeId, TerminateAssignmentRequest request)
    {
        var assignment = await _unitOfWork.EmployeeScheduleAssignments.GetByIdAsync(assignmentId);
        if (assignment == null) return false;

        assignment.EndDate = request.TerminationDate;
        assignment.TerminatedByEmployeeId = terminatedByEmployeeId;
        assignment.TerminatedAt = DateTime.UtcNow;
        assignment.TerminationReason = request.Reason;
        assignment.IsActive = false;
        assignment.ModifiedAt = DateTime.UtcNow;

        await _unitOfWork.EmployeeScheduleAssignments.UpdateAsync(assignment);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    public async Task<List<EmployeeScheduleAssignmentDto>> GetEmployeeAssignmentsAsync(Guid employeeId)
    {
        var assignments = await _unitOfWork.EmployeeScheduleAssignments.GetByEmployeeAsync(employeeId);
        return assignments.Select(MapToAssignmentDto).ToList();
    }

    public async Task<List<EmployeeScheduleAssignmentDto>> GetScheduleAssignmentsAsync(Guid scheduleId)
    {
        var assignments = await _unitOfWork.EmployeeScheduleAssignments.GetByScheduleAsync(scheduleId);
        return assignments.Select(MapToAssignmentDto).ToList();
    }

    #endregion

    #region Employee Schedule View

    public async Task<MyScheduleDto> GetEmployeeScheduleAsync(Guid employeeId)
    {
        var result = new MyScheduleDto();
        
        var currentAssignment = await _unitOfWork.EmployeeScheduleAssignments.GetCurrentAssignmentAsync(employeeId);
        if (currentAssignment?.WorkSchedule == null)
        {
            return result;
        }

        var schedule = currentAssignment.WorkSchedule;
        result.CurrentSchedule = await MapToWorkScheduleDto(schedule);

        // Today's schedule
        var today = DateTime.Today;
        var dayOfWeek = (int)today.DayOfWeek;
        var todayScheduleDay = schedule.ScheduleDays.FirstOrDefault(d => d.DayOfWeek == dayOfWeek);

        result.Today = new TodayScheduleDto
        {
            Date = today,
            DayName = today.DayOfWeek.ToString(),
            IsWorkDay = todayScheduleDay?.IsWorkDay ?? false,
            ShiftName = todayScheduleDay?.Shift?.Name,
            StartTime = todayScheduleDay?.EffectiveStartTime.ToString(@"hh\:mm"),
            EndTime = todayScheduleDay?.EffectiveEndTime.ToString(@"hh\:mm"),
            GraceEnabled = todayScheduleDay?.GraceEnabled ?? schedule.DefaultGraceEnabled,
            GraceMinutes = todayScheduleDay?.GraceMinutes ?? schedule.DefaultGraceMinutes,
            OvertimeEnabled = todayScheduleDay?.OvertimeEnabled ?? schedule.DefaultOvertimeEnabled,
            DayType = todayScheduleDay?.DayType.ToString() ?? "Regular",
            Notes = todayScheduleDay?.Notes
        };

        // Week schedule (current week)
        var startOfWeek = today.AddDays(-(int)today.DayOfWeek);
        for (int i = 0; i < 7; i++)
        {
            var date = startOfWeek.AddDays(i);
            var dow = (int)date.DayOfWeek;
            var daySchedule = schedule.ScheduleDays.FirstOrDefault(d => d.DayOfWeek == dow);

            result.WeekSchedule.Add(new WeekScheduleDto
            {
                Date = date,
                DayOfWeek = dow,
                DayName = date.DayOfWeek.ToString(),
                IsWorkDay = daySchedule?.IsWorkDay ?? false,
                IsToday = date == today,
                ShiftName = daySchedule?.Shift?.Name,
                StartTime = daySchedule?.EffectiveStartTime.ToString(@"hh\:mm"),
                EndTime = daySchedule?.EffectiveEndTime.ToString(@"hh\:mm"),
                DayType = daySchedule?.DayType.ToString() ?? "Regular"
            });
        }

        // Get upcoming schedule changes
        var futureAssignments = await _unitOfWork.EmployeeScheduleAssignments.GetByEmployeeAsync(employeeId);
        result.UpcomingChanges = futureAssignments
            .Where(a => a.StartDate > today && a.IsActive)
            .Select(MapToAssignmentDto)
            .ToList();

        return result;
    }

    public async Task<TodayScheduleDto?> GetTodayScheduleAsync(Guid employeeId)
    {
        var assignment = await _unitOfWork.EmployeeScheduleAssignments.GetCurrentAssignmentAsync(employeeId);
        if (assignment?.WorkSchedule == null) return null;

        var schedule = assignment.WorkSchedule;
        var today = DateTime.Today;
        var dayOfWeek = (int)today.DayOfWeek;
        var todayScheduleDay = schedule.ScheduleDays.FirstOrDefault(d => d.DayOfWeek == dayOfWeek);

        return new TodayScheduleDto
        {
            Date = today,
            DayName = today.DayOfWeek.ToString(),
            IsWorkDay = todayScheduleDay?.IsWorkDay ?? false,
            ShiftName = todayScheduleDay?.Shift?.Name,
            StartTime = todayScheduleDay?.EffectiveStartTime.ToString(@"hh\:mm"),
            EndTime = todayScheduleDay?.EffectiveEndTime.ToString(@"hh\:mm"),
            GraceEnabled = todayScheduleDay?.GraceEnabled ?? schedule.DefaultGraceEnabled,
            GraceMinutes = todayScheduleDay?.GraceMinutes ?? schedule.DefaultGraceMinutes,
            OvertimeEnabled = todayScheduleDay?.OvertimeEnabled ?? schedule.DefaultOvertimeEnabled,
            DayType = todayScheduleDay?.DayType.ToString() ?? "Regular",
            Notes = todayScheduleDay?.Notes
        };
    }

    #endregion

    #region Attendance Calculation

    public async Task<AttendanceCalculationDto> CalculateAttendanceAsync(Guid employeeId, DateTime date, DateTime? clockIn, DateTime? clockOut)
    {
        var result = new AttendanceCalculationDto { Date = date };

        var assignment = await _unitOfWork.EmployeeScheduleAssignments.GetAssignmentForDateAsync(employeeId, date);
        if (assignment?.WorkSchedule == null)
        {
            // No schedule - just calculate raw hours
            if (clockIn.HasValue && clockOut.HasValue)
            {
                result.ActualClockIn = clockIn;
                result.ActualClockOut = clockOut;
                result.ActualMinutes = (int)(clockOut.Value - clockIn.Value).TotalMinutes;
                result.RegularMinutes = result.ActualMinutes;
                result.PaidMinutes = result.ActualMinutes;
                result.TotalHours = result.ActualMinutes / 60.0;
                result.RegularHours = result.TotalHours;
            }
            return result;
        }

        var schedule = assignment.WorkSchedule;
        var dayOfWeek = (int)date.DayOfWeek;
        var daySchedule = schedule.ScheduleDays.FirstOrDefault(d => d.DayOfWeek == dayOfWeek);

        if (daySchedule == null || !daySchedule.IsWorkDay)
        {
            // Off day - any work is overtime
            if (clockIn.HasValue && clockOut.HasValue)
            {
                result.ActualClockIn = clockIn;
                result.ActualClockOut = clockOut;
                result.ActualMinutes = (int)(clockOut.Value - clockIn.Value).TotalMinutes;
                
                var offDayOvertimeEnabled = schedule.DefaultOvertimeEnabled;
                if (offDayOvertimeEnabled)
                {
                    result.HasOvertime = true;
                    result.OvertimeMinutes = result.ActualMinutes;
                    result.IsDoubleOvertime = true;
                    result.OvertimeRate = daySchedule?.Shift?.DoubleOvertimeRateMultiplier ?? 2.0m;
                    result.PaidMinutes = (int)(result.OvertimeMinutes * result.OvertimeRate);
                }
                else
                {
                    result.RegularMinutes = result.ActualMinutes;
                    result.PaidMinutes = result.ActualMinutes;
                }
                
                result.TotalHours = result.ActualMinutes / 60.0;
                result.OvertimeHours = result.OvertimeMinutes / 60.0;
            }
            return result;
        }

        var shift = daySchedule.Shift;
        if (shift == null) return result;

        // Scheduled times
        result.ShiftId = shift.Id;
        result.ShiftName = shift.Name;
        result.ScheduledStart = daySchedule.CustomStartTime ?? shift.StartTime;
        result.ScheduledEnd = daySchedule.CustomEndTime ?? shift.EndTime;
        result.ScheduledMinutes = shift.WorkingMinutes;

        if (!clockIn.HasValue) return result;

        result.ActualClockIn = clockIn;
        result.ActualClockOut = clockOut;

        // Calculate late arrival
        var scheduledStartDateTime = date.Add(result.ScheduledStart.Value);
        var graceEnabled = daySchedule.GraceEnabled ?? schedule.DefaultGraceEnabled;
        var graceMinutes = daySchedule.GraceMinutes ?? schedule.DefaultGraceMinutes;

        if (clockIn.Value > scheduledStartDateTime)
        {
            var lateMinutes = (int)(clockIn.Value - scheduledStartDateTime).TotalMinutes;
            
            if (graceEnabled && lateMinutes <= graceMinutes)
            {
                // Within grace period
                result.GraceApplied = true;
                result.LateMinutes = 0;
            }
            else
            {
                result.IsLate = true;
                result.LateMinutes = lateMinutes;
            }
        }

        if (!clockOut.HasValue) return result;

        // Calculate early departure
        var scheduledEndDateTime = shift.IsOvernight 
            ? date.AddDays(1).Add(result.ScheduledEnd.Value)
            : date.Add(result.ScheduledEnd.Value);

        if (clockOut.Value < scheduledEndDateTime)
        {
            result.IsEarlyDeparture = true;
            result.EarlyDepartureMinutes = (int)(scheduledEndDateTime - clockOut.Value).TotalMinutes;
        }

        // Calculate actual minutes worked
        result.ActualMinutes = (int)(clockOut.Value - clockIn.Value).TotalMinutes;

        // Determine overtime
        var overtimeEnabled = daySchedule.OvertimeEnabled ?? schedule.DefaultOvertimeEnabled;
        
        if (result.ActualMinutes > result.ScheduledMinutes && overtimeEnabled)
        {
            var overtimeMinutes = result.ActualMinutes - result.ScheduledMinutes;
            
            if (overtimeMinutes >= shift.MinimumOvertimeMinutes)
            {
                // Cap overtime at maximum
                overtimeMinutes = Math.Min(overtimeMinutes, shift.MaxOvertimeMinutesPerDay);
                
                result.HasOvertime = true;
                result.OvertimeMinutes = overtimeMinutes;
                result.OvertimeRate = shift.OvertimeRateMultiplier;
                result.RegularMinutes = result.ScheduledMinutes;
            }
            else
            {
                result.RegularMinutes = result.ActualMinutes;
            }
        }
        else
        {
            result.RegularMinutes = Math.Min(result.ActualMinutes, result.ScheduledMinutes);
        }

        // Calculate paid minutes
        result.PaidMinutes = result.RegularMinutes + (int)(result.OvertimeMinutes * result.OvertimeRate);

        // Calculate hours
        result.TotalHours = result.ActualMinutes / 60.0;
        result.RegularHours = result.RegularMinutes / 60.0;
        result.OvertimeHours = result.OvertimeMinutes / 60.0;

        return result;
    }

    #endregion

    #region Private Helpers

    private static string GenerateScheduleCode(string name)
    {
        var code = string.Join("", name.Split(' ').Select(w => w.Length > 0 ? w[0].ToString().ToUpper() : ""));
        return code.Length > 10 ? code.Substring(0, 10) : code;
    }

    private static ShiftDto MapToShiftDto(Shift shift)
    {
        return new ShiftDto
        {
            Id = shift.Id,
            Name = shift.Name,
            Description = shift.Description,
            StartTime = shift.StartTime.ToString(@"hh\:mm"),
            EndTime = shift.EndTime.ToString(@"hh\:mm"),
            IsOvernight = shift.IsOvernight,
            BreakDurationMinutes = shift.BreakDurationMinutes,
            IsBreakPaid = shift.IsBreakPaid,
            IsFlexible = shift.IsFlexible,
            CoreStartTime = shift.CoreStartTime?.ToString(@"hh\:mm"),
            CoreEndTime = shift.CoreEndTime?.ToString(@"hh\:mm"),
            FlexibleWindowMinutes = shift.FlexibleWindowMinutes,
            GraceEnabled = shift.GraceEnabled,
            GracePeriodMinutes = shift.GracePeriodMinutes,
            EarlyDepartureTrackingEnabled = shift.EarlyDepartureTrackingEnabled,
            EarlyDepartureThresholdMinutes = shift.EarlyDepartureThresholdMinutes,
            OvertimeEnabled = shift.OvertimeEnabled,
            MinimumOvertimeMinutes = shift.MinimumOvertimeMinutes,
            OvertimeRateMultiplier = shift.OvertimeRateMultiplier,
            DoubleOvertimeRateMultiplier = shift.DoubleOvertimeRateMultiplier,
            MaxOvertimeMinutesPerDay = shift.MaxOvertimeMinutesPerDay,
            TotalShiftMinutes = shift.TotalShiftMinutes,
            WorkingMinutes = shift.WorkingMinutes,
            IsActive = shift.IsActive
        };
    }

    private static ShiftListItemDto MapToShiftListItemDto(Shift shift)
    {
        return new ShiftListItemDto
        {
            Id = shift.Id,
            Name = shift.Name,
            StartTime = shift.StartTime.ToString(@"hh\:mm"),
            EndTime = shift.EndTime.ToString(@"hh\:mm"),
            IsOvernight = shift.IsOvernight,
            GraceEnabled = shift.GraceEnabled,
            GracePeriodMinutes = shift.GracePeriodMinutes,
            OvertimeEnabled = shift.OvertimeEnabled,
            IsActive = shift.IsActive
        };
    }

    private async Task<WorkScheduleDto> MapToWorkScheduleDto(WorkSchedule schedule)
    {
        return new WorkScheduleDto
        {
            Id = schedule.Id,
            Name = schedule.Name,
            Description = schedule.Description,
            Code = schedule.Code,
            Type = schedule.Type.ToString(),
            RotationDays = schedule.RotationDays,
            RotationStartDate = schedule.RotationStartDate,
            DefaultGraceEnabled = schedule.DefaultGraceEnabled,
            DefaultGraceMinutes = schedule.DefaultGraceMinutes,
            DefaultOvertimeEnabled = schedule.DefaultOvertimeEnabled,
            WorkDaysPerWeek = schedule.WorkDaysPerWeek,
            WorkHoursPerWeek = schedule.WorkHoursPerWeek,
            Days = schedule.ScheduleDays.Select(d => new WorkScheduleDayDto
            {
                Id = d.Id,
                DayOfWeek = d.DayOfWeek,
                DayName = ((DayOfWeek)d.DayOfWeek).ToString(),
                ShiftId = d.ShiftId,
                ShiftName = d.Shift?.Name,
                IsWorkDay = d.IsWorkDay,
                CustomStartTime = d.CustomStartTime?.ToString(@"hh\:mm"),
                CustomEndTime = d.CustomEndTime?.ToString(@"hh\:mm"),
                GraceEnabled = d.GraceEnabled,
                GraceMinutes = d.GraceMinutes,
                OvertimeEnabled = d.OvertimeEnabled,
                DayType = d.DayType.ToString(),
                Notes = d.Notes
            }).OrderBy(d => d.DayOfWeek).ToList(),
            AssignedEmployeesCount = await _unitOfWork.WorkSchedules.GetAssignedEmployeesCountAsync(schedule.Id),
            IsActive = schedule.IsActive,
            CreatedAt = schedule.CreatedAt,
            CreatedBy = schedule.CreatedByEmployee?.FullName
        };
    }

    private static EmployeeScheduleAssignmentDto MapToAssignmentDto(EmployeeScheduleAssignment assignment)
    {
        return new EmployeeScheduleAssignmentDto
        {
            Id = assignment.Id,
            EmployeeId = assignment.EmployeeId,
            EmployeeName = assignment.Employee?.FullName ?? "",
            EmployeeCode = assignment.Employee?.EmployeeCode ?? "",
            WorkScheduleId = assignment.WorkScheduleId,
            WorkScheduleName = assignment.WorkSchedule?.Name ?? "",
            WorkScheduleCode = assignment.WorkSchedule?.Code ?? "",
            StartDate = assignment.StartDate,
            EndDate = assignment.EndDate,
            Priority = assignment.Priority,
            Reason = assignment.Reason.ToString(),
            Notes = assignment.Notes,
            IsCurrent = assignment.IsCurrent,
            IsFuture = assignment.IsFuture,
            IsPast = assignment.IsPast,
            IsActive = assignment.IsActive,
            AssignedAt = assignment.AssignedAt,
            AssignedBy = assignment.AssignedByEmployee?.FullName
        };
    }

    private async Task<EmployeeScheduleAssignmentDto?> GetAssignmentDtoAsync(Guid assignmentId)
    {
        var assignments = await _unitOfWork.EmployeeScheduleAssignments.GetByEmployeeAsync(Guid.Empty);
        var assignment = assignments.FirstOrDefault(a => a.Id == assignmentId);
        if (assignment == null) return null;
        return MapToAssignmentDto(assignment);
    }

    #endregion
}
