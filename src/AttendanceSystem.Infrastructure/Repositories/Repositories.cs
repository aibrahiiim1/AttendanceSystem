using AttendanceSystem.Application.Interfaces.Repositories;
using AttendanceSystem.Domain.Entities;
using AttendanceSystem.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AttendanceSystem.Infrastructure.Repositories;

/// <summary>
/// Generic repository implementation
/// </summary>
public class Repository<T> : IRepository<T> where T : class
{
    protected readonly AttendanceDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public Repository(AttendanceDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public virtual async Task<T?> GetByIdAsync(Guid id)
    {
        return await _dbSet.FindAsync(id);
    }

    public virtual async Task<IEnumerable<T>> GetAllAsync()
    {
        return await _dbSet.ToListAsync();
    }

    public virtual async Task<T> AddAsync(T entity)
    {
        await _dbSet.AddAsync(entity);
        return entity;
    }

    public virtual Task UpdateAsync(T entity)
    {
        _dbSet.Update(entity);
        return Task.CompletedTask;
    }

    public virtual Task DeleteAsync(T entity)
    {
        _dbSet.Remove(entity);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Employee repository implementation
/// </summary>
public class EmployeeRepository : Repository<Employee>, IEmployeeRepository
{
    public EmployeeRepository(AttendanceDbContext context) : base(context) { }

    public async Task<Employee?> GetByEmailAsync(string email)
    {
        return await _dbSet
            .Include(e => e.Company)
            .Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.Email.ToLower() == email.ToLower());
    }

    public async Task<Employee?> GetByEmployeeCodeAsync(string employeeCode)
    {
        return await _dbSet
            .Include(e => e.Company)
            .Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.EmployeeCode == employeeCode);
    }

    public async Task<Employee?> GetByIdWithDetailsAsync(Guid id)
    {
        return await _dbSet
            .Include(e => e.Company)
            .Include(e => e.Department)
            .Include(e => e.DeviceBindings.Where(d => d.IsActive))
            .Include(e => e.AssignedLocations)
                .ThenInclude(al => al.Location)
            .FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task<IEnumerable<Employee>> GetByDepartmentAsync(Guid departmentId)
    {
        return await _dbSet
            .Where(e => e.DepartmentId == departmentId && e.IsActive)
            .ToListAsync();
    }

    public async Task<IEnumerable<Employee>> GetByCompanyAsync(Guid companyId)
    {
        return await _dbSet
            .Include(e => e.Department)
            .Where(e => e.CompanyId == companyId && e.IsActive)
            .ToListAsync();
    }
}

/// <summary>
/// Device binding repository implementation
/// </summary>
public class DeviceBindingRepository : Repository<DeviceBinding>, IDeviceBindingRepository
{
    public DeviceBindingRepository(AttendanceDbContext context) : base(context) { }

    public async Task<DeviceBinding?> GetActiveBindingAsync(Guid employeeId)
    {
        return await _dbSet
            .FirstOrDefaultAsync(d => d.EmployeeId == employeeId && d.IsActive);
    }

    public async Task<DeviceBinding?> GetByDeviceIdAsync(string deviceIdHash)
    {
        return await _dbSet
            .FirstOrDefaultAsync(d => d.DeviceIdHash == deviceIdHash && d.IsActive);
    }

    public async Task<int> GetDeviceChangeCountAsync(Guid employeeId, DateTime fromDate)
    {
        return await _dbSet
            .CountAsync(d => d.EmployeeId == employeeId && d.CreatedAt >= fromDate);
    }
}

/// <summary>
/// Refresh token repository implementation
/// </summary>
public class RefreshTokenRepository : Repository<RefreshToken>, IRefreshTokenRepository
{
    public RefreshTokenRepository(AttendanceDbContext context) : base(context) { }

    public async Task<RefreshToken?> GetByTokenHashAsync(string tokenHash)
    {
        return await _dbSet
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash);
    }

    public async Task RevokeAsync(Guid tokenId, string? ipAddress = null)
    {
        var token = await _dbSet.FindAsync(tokenId);
        if (token != null)
        {
            token.IsRevoked = true;
            token.RevokedAt = DateTime.UtcNow;
            token.RevokedByIp = ipAddress;
        }
    }

    public async Task RevokeAllForEmployeeAsync(Guid employeeId, string? ipAddress = null)
    {
        var tokens = await _dbSet
            .Where(t => t.EmployeeId == employeeId && !t.IsRevoked)
            .ToListAsync();

        foreach (var token in tokens)
        {
            token.IsRevoked = true;
            token.RevokedAt = DateTime.UtcNow;
            token.RevokedByIp = ipAddress;
        }
    }
}

/// <summary>
/// Attendance log repository implementation
/// </summary>
public class AttendanceLogRepository : Repository<AttendanceLog>, IAttendanceLogRepository
{
    public AttendanceLogRepository(AttendanceDbContext context) : base(context) { }

    public async Task<AttendanceLog?> GetTodayAttendanceAsync(Guid employeeId)
    {
        var today = DateTime.Today;
        return await _dbSet
            .Include(a => a.ClockInLocation)
            .Include(a => a.ClockOutLocation)
            .FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.AttendanceDate == today);
    }

    public async Task<AttendanceLog?> GetByDateAsync(Guid employeeId, DateTime date)
    {
        return await _dbSet
            .Include(a => a.ClockInLocation)
            .Include(a => a.ClockOutLocation)
            .FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.AttendanceDate == date.Date);
    }

    public async Task<IEnumerable<AttendanceLog>> GetHistoryAsync(Guid employeeId, DateTime fromDate, DateTime toDate, int page, int pageSize)
    {
        return await _dbSet
            .Include(a => a.ClockInLocation)
            .Include(a => a.ClockOutLocation)
            .Where(a => a.EmployeeId == employeeId && a.AttendanceDate >= fromDate && a.AttendanceDate <= toDate)
            .OrderByDescending(a => a.AttendanceDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<IEnumerable<AttendanceLog>> GetByDateRangeAsync(Guid employeeId, DateTime fromDate, DateTime toDate)
    {
        return await _dbSet
            .Include(a => a.ClockInLocation)
            .Include(a => a.ClockOutLocation)
            .Where(a => a.EmployeeId == employeeId && a.AttendanceDate >= fromDate.Date && a.AttendanceDate <= toDate.Date)
            .OrderByDescending(a => a.AttendanceDate)
            .ToListAsync();
    }

    public async Task<int> GetTotalCountAsync(Guid employeeId, DateTime fromDate, DateTime toDate)
    {
        return await _dbSet
            .CountAsync(a => a.EmployeeId == employeeId && a.AttendanceDate >= fromDate && a.AttendanceDate <= toDate);
    }
}

/// <summary>
/// Company location repository implementation
/// </summary>
public class CompanyLocationRepository : Repository<CompanyLocation>, ICompanyLocationRepository
{
    public CompanyLocationRepository(AttendanceDbContext context) : base(context) { }

    public async Task<IEnumerable<CompanyLocation>> GetByCompanyAsync(Guid companyId)
    {
        return await _dbSet
            .Where(l => l.CompanyId == companyId && l.IsActive)
            .ToListAsync();
    }

    public async Task<IEnumerable<CompanyLocation>> GetEmployeeLocationsAsync(Guid employeeId)
    {
        return await _context.EmployeeLocations
            .Where(el => el.EmployeeId == employeeId && el.IsActive)
            .Include(el => el.Location)
            .Select(el => el.Location)
            .Where(l => l.IsActive)
            .ToListAsync();
    }
}

/// <summary>
/// Attendance rejection repository implementation
/// </summary>
public class AttendanceRejectionRepository : Repository<AttendanceRejection>, IAttendanceRejectionRepository
{
    public AttendanceRejectionRepository(AttendanceDbContext context) : base(context) { }

    public async Task<IEnumerable<AttendanceRejection>> GetByEmployeeAsync(Guid employeeId, DateTime fromDate, DateTime toDate)
    {
        return await _dbSet
            .Where(r => r.EmployeeId == employeeId && r.AttemptTime >= fromDate && r.AttemptTime <= toDate)
            .OrderByDescending(r => r.AttemptTime)
            .ToListAsync();
    }

    public async Task<IEnumerable<AttendanceRejection>> GetRecentAsync(int count)
    {
        return await _dbSet
            .Include(r => r.Employee)
            .OrderByDescending(r => r.AttemptTime)
            .Take(count)
            .ToListAsync();
    }
}

/// <summary>
/// Security alert repository implementation
/// </summary>
public class SecurityAlertRepository : Repository<SecurityAlert>, ISecurityAlertRepository
{
    public SecurityAlertRepository(AttendanceDbContext context) : base(context) { }

    public async Task<IEnumerable<SecurityAlert>> GetUnresolvedAsync()
    {
        return await _dbSet
            .Include(a => a.Employee)
            .Where(a => !a.IsResolved)
            .OrderByDescending(a => a.Severity)
            .ThenByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<SecurityAlert>> GetByEmployeeAsync(Guid employeeId)
    {
        return await _dbSet
            .Where(a => a.EmployeeId == employeeId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public async Task ResolveAsync(Guid alertId, string resolvedBy, string resolution)
    {
        var alert = await _dbSet.FindAsync(alertId);
        if (alert != null)
        {
            alert.IsResolved = true;
            alert.ResolvedAt = DateTime.UtcNow;
            alert.ResolvedBy = resolvedBy;
            alert.Resolution = resolution;
        }
    }
}

/// <summary>
/// Audit log repository implementation
/// </summary>
public class AuditLogRepository : Repository<AuditLog>, IAuditLogRepository
{
    public AuditLogRepository(AttendanceDbContext context) : base(context) { }

    public async Task<IEnumerable<AuditLog>> GetByEmployeeAsync(Guid employeeId, int page, int pageSize)
    {
        return await _dbSet
            .Where(a => a.EmployeeId == employeeId)
            .OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<IEnumerable<AuditLog>> GetByEntityAsync(string entityType, string entityId)
    {
        return await _dbSet
            .Where(a => a.EntityType == entityType && a.EntityId == entityId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }
}

/// <summary>
/// Shift repository implementation
/// </summary>
public class ShiftRepository : Repository<Shift>, IShiftRepository
{
    public ShiftRepository(AttendanceDbContext context) : base(context) { }

    public async Task<Shift?> GetCurrentShiftAsync(Guid employeeId)
    {
        var today = DateTime.Today;
        return await _context.EmployeeShifts
            .Where(es => es.EmployeeId == employeeId && es.IsActive &&
                         es.EffectiveFrom <= today &&
                         (es.EffectiveTo == null || es.EffectiveTo >= today))
            .Include(es => es.Shift)
            .Select(es => es.Shift)
            .FirstOrDefaultAsync(s => s.IsActive);
    }

    public async Task<IEnumerable<Shift>> GetByCompanyAsync(Guid companyId)
    {
        return await _dbSet
            .Where(s => s.CompanyId == companyId && s.IsActive)
            .ToListAsync();
    }
}

/// <summary>
/// Employee location repository implementation
/// </summary>
public class EmployeeLocationRepository : Repository<EmployeeLocation>, IEmployeeLocationRepository
{
    public EmployeeLocationRepository(AttendanceDbContext context) : base(context) { }

    public async Task<IEnumerable<EmployeeLocation>> GetByEmployeeAsync(Guid employeeId)
    {
        return await _dbSet
            .Include(el => el.Location)
            .Where(el => el.EmployeeId == employeeId && el.IsActive)
            .ToListAsync();
    }

    public async Task<EmployeeLocation?> GetByEmployeeAndLocationAsync(Guid employeeId, Guid locationId)
    {
        return await _dbSet
            .FirstOrDefaultAsync(el => el.EmployeeId == employeeId && 
                                       el.CompanyLocationId == locationId && 
                                       el.IsActive);
    }
}

/// <summary>
/// Employee shift repository implementation
/// </summary>
public class EmployeeShiftRepository : Repository<EmployeeShift>, IEmployeeShiftRepository
{
    public EmployeeShiftRepository(AttendanceDbContext context) : base(context) { }

    public async Task<IEnumerable<EmployeeShift>> GetByEmployeeAsync(Guid employeeId)
    {
        return await _dbSet
            .Include(es => es.Shift)
            .Where(es => es.EmployeeId == employeeId)
            .OrderByDescending(es => es.EffectiveFrom)
            .ToListAsync();
    }

    public async Task<EmployeeShift?> GetActiveShiftAsync(Guid employeeId)
    {
        var today = DateTime.Today;
        return await _dbSet
            .Include(es => es.Shift)
            .FirstOrDefaultAsync(es => es.EmployeeId == employeeId && 
                                       es.IsActive &&
                                       es.EffectiveFrom <= today &&
                                       (es.EffectiveTo == null || es.EffectiveTo >= today));
    }
}

/// <summary>
/// Department repository implementation
/// </summary>
public class DepartmentRepository : Repository<Department>, IDepartmentRepository
{
    public DepartmentRepository(AttendanceDbContext context) : base(context) { }

    public async Task<IEnumerable<Department>> GetByCompanyAsync(Guid companyId)
    {
        return await _dbSet
            .Where(d => d.CompanyId == companyId && d.IsActive)
            .OrderBy(d => d.Name)
            .ToListAsync();
    }

    public async Task<Department?> GetByCodeAsync(Guid companyId, string code)
    {
        return await _dbSet
            .FirstOrDefaultAsync(d => d.CompanyId == companyId && d.Code == code);
    }
}

/// <summary>
/// Work schedule repository implementation
/// </summary>
public class WorkScheduleRepository : Repository<WorkSchedule>, IWorkScheduleRepository
{
    public WorkScheduleRepository(AttendanceDbContext context) : base(context) { }

    public async Task<IEnumerable<WorkSchedule>> GetByCompanyAsync(Guid companyId)
    {
        return await _dbSet
            .Include(s => s.ScheduleDays)
                .ThenInclude(d => d.Shift)
            .Where(s => s.CompanyId == companyId)
            .OrderBy(s => s.Name)
            .ToListAsync();
    }

    public async Task<WorkSchedule?> GetByCodeAsync(Guid companyId, string code)
    {
        return await _dbSet
            .Include(s => s.ScheduleDays)
                .ThenInclude(d => d.Shift)
            .FirstOrDefaultAsync(s => s.CompanyId == companyId && s.Code == code);
    }

    public async Task<WorkSchedule?> GetWithDaysAsync(Guid id)
    {
        return await _dbSet
            .Include(s => s.ScheduleDays)
                .ThenInclude(d => d.Shift)
            .Include(s => s.CreatedByEmployee)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<int> GetAssignedEmployeesCountAsync(Guid scheduleId)
    {
        return await _context.EmployeeScheduleAssignments
            .CountAsync(a => a.WorkScheduleId == scheduleId && a.IsActive);
    }
}

/// <summary>
/// Work schedule day repository implementation
/// </summary>
public class WorkScheduleDayRepository : Repository<WorkScheduleDay>, IWorkScheduleDayRepository
{
    public WorkScheduleDayRepository(AttendanceDbContext context) : base(context) { }

    public async Task<IEnumerable<WorkScheduleDay>> GetByScheduleAsync(Guid scheduleId)
    {
        return await _dbSet
            .Include(d => d.Shift)
            .Where(d => d.WorkScheduleId == scheduleId)
            .OrderBy(d => d.DayOfWeek)
            .ToListAsync();
    }

    public async Task<WorkScheduleDay?> GetByScheduleAndDayAsync(Guid scheduleId, int dayOfWeek)
    {
        return await _dbSet
            .Include(d => d.Shift)
            .FirstOrDefaultAsync(d => d.WorkScheduleId == scheduleId && d.DayOfWeek == dayOfWeek);
    }

    public async Task DeleteByScheduleAsync(Guid scheduleId)
    {
        var days = await _dbSet.Where(d => d.WorkScheduleId == scheduleId).ToListAsync();
        _dbSet.RemoveRange(days);
    }
}

/// <summary>
/// Employee schedule assignment repository implementation
/// </summary>
public class EmployeeScheduleAssignmentRepository : Repository<EmployeeScheduleAssignment>, IEmployeeScheduleAssignmentRepository
{
    public EmployeeScheduleAssignmentRepository(AttendanceDbContext context) : base(context) { }

    public async Task<IEnumerable<EmployeeScheduleAssignment>> GetByEmployeeAsync(Guid employeeId)
    {
        return await _dbSet
            .Include(a => a.WorkSchedule)
            .Include(a => a.AssignedByEmployee)
            .Where(a => a.EmployeeId == employeeId)
            .OrderByDescending(a => a.StartDate)
            .ToListAsync();
    }

    public async Task<EmployeeScheduleAssignment?> GetCurrentAssignmentAsync(Guid employeeId)
    {
        var today = DateTime.Today;
        return await _dbSet
            .Include(a => a.WorkSchedule)
                .ThenInclude(s => s.ScheduleDays)
                    .ThenInclude(d => d.Shift)
            .Where(a => a.EmployeeId == employeeId && 
                       a.IsActive &&
                       a.StartDate <= today &&
                       (a.EndDate == null || a.EndDate >= today))
            .OrderByDescending(a => a.Priority)
            .ThenByDescending(a => a.StartDate)
            .FirstOrDefaultAsync();
    }

    public async Task<EmployeeScheduleAssignment?> GetAssignmentForDateAsync(Guid employeeId, DateTime date)
    {
        return await _dbSet
            .Include(a => a.WorkSchedule)
                .ThenInclude(s => s.ScheduleDays)
                    .ThenInclude(d => d.Shift)
            .Where(a => a.EmployeeId == employeeId && 
                       a.IsActive &&
                       a.StartDate <= date &&
                       (a.EndDate == null || a.EndDate >= date))
            .OrderByDescending(a => a.Priority)
            .ThenByDescending(a => a.StartDate)
            .FirstOrDefaultAsync();
    }

    public async Task<IEnumerable<EmployeeScheduleAssignment>> GetByScheduleAsync(Guid scheduleId)
    {
        return await _dbSet
            .Include(a => a.Employee)
            .Where(a => a.WorkScheduleId == scheduleId)
            .OrderBy(a => a.Employee.LastName)
            .ThenBy(a => a.Employee.FirstName)
            .ToListAsync();
    }

    public async Task<IEnumerable<EmployeeScheduleAssignment>> GetActiveAssignmentsAsync(Guid companyId)
    {
        var today = DateTime.Today;
        return await _dbSet
            .Include(a => a.Employee)
            .Include(a => a.WorkSchedule)
            .Where(a => a.Employee.CompanyId == companyId && 
                       a.IsActive &&
                       a.StartDate <= today &&
                       (a.EndDate == null || a.EndDate >= today))
            .ToListAsync();
    }
}
