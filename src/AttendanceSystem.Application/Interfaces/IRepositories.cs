using AttendanceSystem.Domain.Entities;

namespace AttendanceSystem.Application.Interfaces.Repositories;

/// <summary>
/// Generic repository interface
/// </summary>
public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(Guid id);
    Task<IEnumerable<T>> GetAllAsync();
    Task<T> AddAsync(T entity);
    Task UpdateAsync(T entity);
    Task DeleteAsync(T entity);
}

/// <summary>
/// Employee repository interface
/// </summary>
public interface IEmployeeRepository : IRepository<Employee>
{
    Task<Employee?> GetByEmailAsync(string email);
    Task<Employee?> GetByEmployeeCodeAsync(string employeeCode);
    Task<Employee?> GetByIdWithDetailsAsync(Guid id);
    Task<IEnumerable<Employee>> GetByDepartmentAsync(Guid departmentId);
    Task<IEnumerable<Employee>> GetByCompanyAsync(Guid companyId);
}

/// <summary>
/// Device binding repository interface
/// </summary>
public interface IDeviceBindingRepository : IRepository<DeviceBinding>
{
    Task<DeviceBinding?> GetActiveBindingAsync(Guid employeeId);
    Task<DeviceBinding?> GetByDeviceIdAsync(string deviceIdHash);
    Task<int> GetDeviceChangeCountAsync(Guid employeeId, DateTime fromDate);
}

/// <summary>
/// Refresh token repository interface
/// </summary>
public interface IRefreshTokenRepository : IRepository<RefreshToken>
{
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash);
    Task RevokeAsync(Guid tokenId, string? ipAddress = null);
    Task RevokeAllForEmployeeAsync(Guid employeeId, string? ipAddress = null);
}

/// <summary>
/// Attendance log repository interface
/// </summary>
public interface IAttendanceLogRepository : IRepository<AttendanceLog>
{
    Task<AttendanceLog?> GetTodayAttendanceAsync(Guid employeeId);
    Task<AttendanceLog?> GetByDateAsync(Guid employeeId, DateTime date);
    Task<IEnumerable<AttendanceLog>> GetHistoryAsync(Guid employeeId, DateTime fromDate, DateTime toDate, int page, int pageSize);
    Task<IEnumerable<AttendanceLog>> GetByDateRangeAsync(Guid employeeId, DateTime fromDate, DateTime toDate);
    Task<int> GetTotalCountAsync(Guid employeeId, DateTime fromDate, DateTime toDate);
}

/// <summary>
/// Company location repository interface
/// </summary>
public interface ICompanyLocationRepository : IRepository<CompanyLocation>
{
    Task<IEnumerable<CompanyLocation>> GetByCompanyAsync(Guid companyId);
    Task<IEnumerable<CompanyLocation>> GetEmployeeLocationsAsync(Guid employeeId);
}

/// <summary>
/// Employee location assignment repository interface
/// </summary>
public interface IEmployeeLocationRepository : IRepository<EmployeeLocation>
{
    Task<IEnumerable<EmployeeLocation>> GetByEmployeeAsync(Guid employeeId);
    Task<EmployeeLocation?> GetByEmployeeAndLocationAsync(Guid employeeId, Guid locationId);
}

/// <summary>
/// Attendance rejection repository interface
/// </summary>
public interface IAttendanceRejectionRepository : IRepository<AttendanceRejection>
{
    Task<IEnumerable<AttendanceRejection>> GetByEmployeeAsync(Guid employeeId, DateTime fromDate, DateTime toDate);
    Task<IEnumerable<AttendanceRejection>> GetRecentAsync(int count);
}

/// <summary>
/// Security alert repository interface
/// </summary>
public interface ISecurityAlertRepository : IRepository<SecurityAlert>
{
    Task<IEnumerable<SecurityAlert>> GetUnresolvedAsync();
    Task<IEnumerable<SecurityAlert>> GetByEmployeeAsync(Guid employeeId);
    Task ResolveAsync(Guid alertId, string resolvedBy, string resolution);
}

/// <summary>
/// Audit log repository interface
/// </summary>
public interface IAuditLogRepository : IRepository<AuditLog>
{
    Task<IEnumerable<AuditLog>> GetByEmployeeAsync(Guid employeeId, int page, int pageSize);
    Task<IEnumerable<AuditLog>> GetByEntityAsync(string entityType, string entityId);
}

/// <summary>
/// Shift repository interface
/// </summary>
public interface IShiftRepository : IRepository<Shift>
{
    Task<Shift?> GetCurrentShiftAsync(Guid employeeId);
    Task<IEnumerable<Shift>> GetByCompanyAsync(Guid companyId);
}

/// <summary>
/// Employee shift assignment repository interface
/// </summary>
public interface IEmployeeShiftRepository : IRepository<EmployeeShift>
{
    Task<IEnumerable<EmployeeShift>> GetByEmployeeAsync(Guid employeeId);
    Task<EmployeeShift?> GetActiveShiftAsync(Guid employeeId);
}

/// <summary>
/// Department repository interface
/// </summary>
public interface IDepartmentRepository : IRepository<Department>
{
    Task<IEnumerable<Department>> GetByCompanyAsync(Guid companyId);
    Task<Department?> GetByCodeAsync(Guid companyId, string code);
}

/// <summary>
/// Work schedule repository interface
/// </summary>
public interface IWorkScheduleRepository : IRepository<WorkSchedule>
{
    Task<IEnumerable<WorkSchedule>> GetByCompanyAsync(Guid companyId);
    Task<WorkSchedule?> GetByCodeAsync(Guid companyId, string code);
    Task<WorkSchedule?> GetWithDaysAsync(Guid id);
    Task<int> GetAssignedEmployeesCountAsync(Guid scheduleId);
}

/// <summary>
/// Work schedule day repository interface
/// </summary>
public interface IWorkScheduleDayRepository : IRepository<WorkScheduleDay>
{
    Task<IEnumerable<WorkScheduleDay>> GetByScheduleAsync(Guid scheduleId);
    Task<WorkScheduleDay?> GetByScheduleAndDayAsync(Guid scheduleId, int dayOfWeek);
    Task DeleteByScheduleAsync(Guid scheduleId);
}

/// <summary>
/// Employee schedule assignment repository interface
/// </summary>
public interface IEmployeeScheduleAssignmentRepository : IRepository<EmployeeScheduleAssignment>
{
    Task<IEnumerable<EmployeeScheduleAssignment>> GetByEmployeeAsync(Guid employeeId);
    Task<EmployeeScheduleAssignment?> GetCurrentAssignmentAsync(Guid employeeId);
    Task<EmployeeScheduleAssignment?> GetAssignmentForDateAsync(Guid employeeId, DateTime date);
    Task<IEnumerable<EmployeeScheduleAssignment>> GetByScheduleAsync(Guid scheduleId);
    Task<IEnumerable<EmployeeScheduleAssignment>> GetActiveAssignmentsAsync(Guid companyId);
}

/// <summary>
/// Unit of Work interface
/// </summary>
public interface IUnitOfWork : IDisposable
{
    IEmployeeRepository Employees { get; }
    IDeviceBindingRepository DeviceBindings { get; }
    IRefreshTokenRepository RefreshTokens { get; }
    IAttendanceLogRepository AttendanceLogs { get; }
    ICompanyLocationRepository CompanyLocations { get; }
    IEmployeeLocationRepository EmployeeLocations { get; }
    IAttendanceRejectionRepository AttendanceRejections { get; }
    ISecurityAlertRepository SecurityAlerts { get; }
    IAuditLogRepository AuditLogs { get; }
    IShiftRepository Shifts { get; }
    IEmployeeShiftRepository EmployeeShifts { get; }
    IDepartmentRepository Departments { get; }
    IWorkScheduleRepository WorkSchedules { get; }
    IWorkScheduleDayRepository WorkScheduleDays { get; }
    IEmployeeScheduleAssignmentRepository EmployeeScheduleAssignments { get; }
    
    Task<int> SaveChangesAsync();
    Task BeginTransactionAsync();
    Task CommitTransactionAsync();
    Task RollbackTransactionAsync();
}
