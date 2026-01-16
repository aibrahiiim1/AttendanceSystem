using AttendanceSystem.Application.Interfaces.Repositories;
using AttendanceSystem.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Storage;

namespace AttendanceSystem.Infrastructure.Repositories;

/// <summary>
/// Unit of Work implementation for transaction management
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly AttendanceDbContext _context;
    private IDbContextTransaction? _transaction;
    
    private IEmployeeRepository? _employees;
    private IDeviceBindingRepository? _deviceBindings;
    private IRefreshTokenRepository? _refreshTokens;
    private IAttendanceLogRepository? _attendanceLogs;
    private ICompanyLocationRepository? _companyLocations;
    private IEmployeeLocationRepository? _employeeLocations;
    private IAttendanceRejectionRepository? _attendanceRejections;
    private ISecurityAlertRepository? _securityAlerts;
    private IAuditLogRepository? _auditLogs;
    private IShiftRepository? _shifts;
    private IEmployeeShiftRepository? _employeeShifts;
    private IDepartmentRepository? _departments;
    private IWorkScheduleRepository? _workSchedules;
    private IWorkScheduleDayRepository? _workScheduleDays;
    private IEmployeeScheduleAssignmentRepository? _employeeScheduleAssignments;

    public UnitOfWork(AttendanceDbContext context)
    {
        _context = context;
    }

    public IEmployeeRepository Employees => _employees ??= new EmployeeRepository(_context);
    public IDeviceBindingRepository DeviceBindings => _deviceBindings ??= new DeviceBindingRepository(_context);
    public IRefreshTokenRepository RefreshTokens => _refreshTokens ??= new RefreshTokenRepository(_context);
    public IAttendanceLogRepository AttendanceLogs => _attendanceLogs ??= new AttendanceLogRepository(_context);
    public ICompanyLocationRepository CompanyLocations => _companyLocations ??= new CompanyLocationRepository(_context);
    public IEmployeeLocationRepository EmployeeLocations => _employeeLocations ??= new EmployeeLocationRepository(_context);
    public IAttendanceRejectionRepository AttendanceRejections => _attendanceRejections ??= new AttendanceRejectionRepository(_context);
    public ISecurityAlertRepository SecurityAlerts => _securityAlerts ??= new SecurityAlertRepository(_context);
    public IAuditLogRepository AuditLogs => _auditLogs ??= new AuditLogRepository(_context);
    public IShiftRepository Shifts => _shifts ??= new ShiftRepository(_context);
    public IEmployeeShiftRepository EmployeeShifts => _employeeShifts ??= new EmployeeShiftRepository(_context);
    public IDepartmentRepository Departments => _departments ??= new DepartmentRepository(_context);
    public IWorkScheduleRepository WorkSchedules => _workSchedules ??= new WorkScheduleRepository(_context);
    public IWorkScheduleDayRepository WorkScheduleDays => _workScheduleDays ??= new WorkScheduleDayRepository(_context);
    public IEmployeeScheduleAssignmentRepository EmployeeScheduleAssignments => _employeeScheduleAssignments ??= new EmployeeScheduleAssignmentRepository(_context);

    public async Task<int> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync();
    }

    public async Task BeginTransactionAsync()
    {
        _transaction = await _context.Database.BeginTransactionAsync();
    }

    public async Task CommitTransactionAsync()
    {
        if (_transaction != null)
        {
            await _transaction.CommitAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public async Task RollbackTransactionAsync()
    {
        if (_transaction != null)
        {
            await _transaction.RollbackAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _context.Dispose();
    }
}
