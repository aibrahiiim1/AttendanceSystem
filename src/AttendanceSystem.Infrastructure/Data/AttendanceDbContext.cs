using AttendanceSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AttendanceSystem.Infrastructure.Data;

/// <summary>
/// Application database context
/// </summary>
public class AttendanceDbContext : DbContext
{
    public AttendanceDbContext(DbContextOptions<AttendanceDbContext> options) : base(options)
    {
    }

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<CompanyLocation> CompanyLocations => Set<CompanyLocation>();
    public DbSet<EmployeeLocation> EmployeeLocations => Set<EmployeeLocation>();
    public DbSet<Shift> Shifts => Set<Shift>();
    public DbSet<EmployeeShift> EmployeeShifts => Set<EmployeeShift>();
    public DbSet<WorkSchedule> WorkSchedules => Set<WorkSchedule>();
    public DbSet<WorkScheduleDay> WorkScheduleDays => Set<WorkScheduleDay>();
    public DbSet<EmployeeScheduleAssignment> EmployeeScheduleAssignments => Set<EmployeeScheduleAssignment>();
    public DbSet<DeviceBinding> DeviceBindings => Set<DeviceBinding>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AttendanceLog> AttendanceLogs => Set<AttendanceLog>();
    public DbSet<AttendanceRejection> AttendanceRejections => Set<AttendanceRejection>();
    public DbSet<SecurityAlert> SecurityAlerts => Set<SecurityAlert>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Company
        modelBuilder.Entity<Company>(entity =>
        {
            entity.ToTable("Companies");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(50);
            entity.HasIndex(e => e.Code).IsUnique();
        });

        // Department
        modelBuilder.Entity<Department>(entity =>
        {
            entity.ToTable("Departments");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(50);
            entity.HasOne(d => d.Company).WithMany(c => c.Departments).HasForeignKey(d => d.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(e => new { e.CompanyId, e.Code }).IsUnique();
        });

        // Employee
        modelBuilder.Entity<Employee>(entity =>
        {
            entity.ToTable("Employees");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EmployeeCode).IsRequired().HasMaxLength(50);
            entity.Property(e => e.FirstName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.LastName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(200);
            entity.Property(e => e.PasswordHash).IsRequired();
            entity.Property(e => e.PasswordSalt).IsRequired();
            entity.HasOne(e => e.Company).WithMany(c => c.Employees).HasForeignKey(e => e.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Department).WithMany(d => d.Employees).HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => new { e.CompanyId, e.EmployeeCode }).IsUnique();
            entity.Ignore(e => e.FullName);
        });

        // CompanyLocation
        modelBuilder.Entity<CompanyLocation>(entity =>
        {
            entity.ToTable("CompanyLocations");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Latitude).HasPrecision(10, 7);
            entity.Property(e => e.Longitude).HasPrecision(10, 7);
            entity.HasOne(e => e.Company).WithMany(c => c.Locations).HasForeignKey(e => e.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });

        // EmployeeLocation
        modelBuilder.Entity<EmployeeLocation>(entity =>
        {
            entity.ToTable("EmployeeLocations");
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.Employee).WithMany(emp => emp.AssignedLocations).HasForeignKey(e => e.EmployeeId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Location).WithMany(loc => loc.EmployeeLocations).HasForeignKey(e => e.CompanyLocationId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => new { e.EmployeeId, e.CompanyLocationId }).IsUnique();
        });

        // Shift
        modelBuilder.Entity<Shift>(entity =>
        {
            entity.ToTable("Shifts");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.OvertimeRateMultiplier).HasPrecision(5, 2);
            entity.Property(e => e.DoubleOvertimeRateMultiplier).HasPrecision(5, 2);
            entity.HasOne(e => e.Company).WithMany(c => c.Shifts).HasForeignKey(e => e.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.Ignore(e => e.TotalShiftMinutes);
            entity.Ignore(e => e.WorkingMinutes);
        });

        // EmployeeShift (legacy - keeping for backward compatibility)
        modelBuilder.Entity<EmployeeShift>(entity =>
        {
            entity.ToTable("EmployeeShifts");
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.Employee).WithMany(emp => emp.EmployeeShifts).HasForeignKey(e => e.EmployeeId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Shift).WithMany(s => s.EmployeeShifts).HasForeignKey(e => e.ShiftId).OnDelete(DeleteBehavior.Cascade);
        });

        // WorkSchedule
        modelBuilder.Entity<WorkSchedule>(entity =>
        {
            entity.ToTable("WorkSchedules");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(20);
            entity.Property(e => e.WorkHoursPerWeek).HasPrecision(5, 2);
            entity.HasOne(e => e.Company).WithMany().HasForeignKey(e => e.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.CreatedByEmployee).WithMany().HasForeignKey(e => e.CreatedByEmployeeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.ModifiedByEmployee).WithMany().HasForeignKey(e => e.ModifiedByEmployeeId).OnDelete(DeleteBehavior.SetNull);
            entity.HasIndex(e => new { e.CompanyId, e.Code }).IsUnique();
        });

        // WorkScheduleDay
        modelBuilder.Entity<WorkScheduleDay>(entity =>
        {
            entity.ToTable("WorkScheduleDays");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.HasOne(e => e.WorkSchedule).WithMany(s => s.ScheduleDays).HasForeignKey(e => e.WorkScheduleId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Shift).WithMany(s => s.ScheduleDays).HasForeignKey(e => e.ShiftId).OnDelete(DeleteBehavior.SetNull);
            entity.HasIndex(e => new { e.WorkScheduleId, e.DayOfWeek }).IsUnique();
            entity.Ignore(e => e.DayName);
            entity.Ignore(e => e.EffectiveStartTime);
            entity.Ignore(e => e.EffectiveEndTime);
        });

        // EmployeeScheduleAssignment
        modelBuilder.Entity<EmployeeScheduleAssignment>(entity =>
        {
            entity.ToTable("EmployeeScheduleAssignments");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.TerminationReason).HasMaxLength(500);
            entity.HasOne(e => e.Employee).WithMany().HasForeignKey(e => e.EmployeeId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.WorkSchedule).WithMany(s => s.Assignments).HasForeignKey(e => e.WorkScheduleId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.AssignedByEmployee).WithMany().HasForeignKey(e => e.AssignedByEmployeeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.TerminatedByEmployee).WithMany().HasForeignKey(e => e.TerminatedByEmployeeId).OnDelete(DeleteBehavior.SetNull);
            entity.HasIndex(e => new { e.EmployeeId, e.IsActive });
            entity.HasIndex(e => new { e.EmployeeId, e.StartDate, e.EndDate });
            entity.Ignore(e => e.IsCurrent);
            entity.Ignore(e => e.IsFuture);
            entity.Ignore(e => e.IsPast);
        });

        // DeviceBinding
        modelBuilder.Entity<DeviceBinding>(entity =>
        {
            entity.ToTable("DeviceBindings");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.DeviceIdHash).IsRequired().HasMaxLength(256);
            entity.HasOne(e => e.Employee).WithMany(emp => emp.DeviceBindings).HasForeignKey(e => e.EmployeeId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => e.DeviceIdHash);
            entity.HasIndex(e => new { e.EmployeeId, e.IsActive });
        });

        // RefreshToken
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("RefreshTokens");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.TokenHash).IsRequired().HasMaxLength(256);
            entity.HasOne(e => e.Employee).WithMany(emp => emp.RefreshTokens).HasForeignKey(e => e.EmployeeId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => e.TokenHash).IsUnique();
            entity.Ignore(e => e.IsExpired);
            entity.Ignore(e => e.IsActive);
        });

        // AttendanceLog
        modelBuilder.Entity<AttendanceLog>(entity =>
        {
            entity.ToTable("AttendanceLogs");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ClockInLatitude).HasPrecision(10, 7);
            entity.Property(e => e.ClockInLongitude).HasPrecision(10, 7);
            entity.Property(e => e.ClockOutLatitude).HasPrecision(10, 7);
            entity.Property(e => e.ClockOutLongitude).HasPrecision(10, 7);
            entity.Property(e => e.OvertimeRate).HasPrecision(5, 2);
            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.Property(e => e.SupervisorNotes).HasMaxLength(1000);
            entity.HasOne(e => e.Employee).WithMany(emp => emp.AttendanceLogs).HasForeignKey(e => e.EmployeeId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.WorkSchedule).WithMany().HasForeignKey(e => e.WorkScheduleId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(e => e.Shift).WithMany().HasForeignKey(e => e.ShiftId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(e => e.ClockInLocation).WithMany().HasForeignKey(e => e.ClockInLocationId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(e => e.ClockOutLocation).WithMany().HasForeignKey(e => e.ClockOutLocationId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(e => e.ApprovedByEmployee).WithMany().HasForeignKey(e => e.ApprovedByEmployeeId).OnDelete(DeleteBehavior.SetNull);
            entity.HasIndex(e => new { e.EmployeeId, e.AttendanceDate }).IsUnique();
            entity.HasIndex(e => e.AttendanceDate);
            entity.Ignore(e => e.TotalHoursWorked);
            entity.Ignore(e => e.RegularHoursWorked);
            entity.Ignore(e => e.OvertimeHoursWorked);
        });

        // AttendanceRejection
        modelBuilder.Entity<AttendanceRejection>(entity =>
        {
            entity.ToTable("AttendanceRejections");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AttemptType).IsRequired().HasMaxLength(20);
            entity.Property(e => e.RejectionMessage).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Latitude).HasPrecision(10, 7);
            entity.Property(e => e.Longitude).HasPrecision(10, 7);
            entity.HasOne(e => e.Employee).WithMany(emp => emp.AttendanceRejections).HasForeignKey(e => e.EmployeeId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => new { e.EmployeeId, e.AttemptTime });
        });

        // SecurityAlert
        modelBuilder.Entity<SecurityAlert>(entity =>
        {
            entity.ToTable("SecurityAlerts");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Message).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Latitude).HasPrecision(10, 7);
            entity.Property(e => e.Longitude).HasPrecision(10, 7);
            entity.HasOne(e => e.Employee).WithMany(emp => emp.SecurityAlerts).HasForeignKey(e => e.EmployeeId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => new { e.IsResolved, e.Severity });
        });

        // AuditLog
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EntityType).IsRequired().HasMaxLength(100);
            entity.HasOne(e => e.Employee).WithMany().HasForeignKey(e => e.EmployeeId).OnDelete(DeleteBehavior.SetNull);
            entity.HasIndex(e => e.CreatedAt);
            entity.HasIndex(e => new { e.EntityType, e.EntityId });
        });

        // Set default decimal precision
        foreach (var property in modelBuilder.Model.GetEntityTypes()
            .SelectMany(t => t.GetProperties())
            .Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
        {
            if (property.GetPrecision() == null)
            {
                property.SetPrecision(18);
                property.SetScale(6);
            }
        }
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is Domain.Common.BaseEntity baseEntity)
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        if (baseEntity.Id == Guid.Empty)
                            baseEntity.Id = Guid.NewGuid();
                        baseEntity.CreatedAt = DateTime.UtcNow;
                        break;
                    case EntityState.Modified:
                        baseEntity.ModifiedAt = DateTime.UtcNow;
                        break;
                }
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
