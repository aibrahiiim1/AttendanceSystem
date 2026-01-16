using System.Security.Cryptography;
using System.Text;
using AttendanceSystem.Domain.Entities;
using AttendanceSystem.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AttendanceSystem.Infrastructure.Data;

/// <summary>
/// Database seeder for initial data
/// </summary>
public class DatabaseSeeder
{
    private readonly AttendanceDbContext _context;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(AttendanceDbContext context, ILogger<DatabaseSeeder> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        try
        {
            // Check if already seeded
            if (await _context.Companies.AnyAsync())
            {
                _logger.LogInformation("Database already seeded");
                return;
            }

            _logger.LogInformation("Seeding database...");

            // Seed Companies
            var company = new Company
            {
                Id = Guid.NewGuid(),
                Name = "TechCorp Solutions",
                Code = "TECH001",
                Address = "123 Tech Street, Silicon Valley, CA",
                Phone = "+1-555-0100",
                Email = "info@techcorp.com",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            await _context.Companies.AddAsync(company);

            // Seed Departments
            var itDept = new Department
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                Name = "Information Technology",
                Code = "IT",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var hrDept = new Department
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                Name = "Human Resources",
                Code = "HR",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var salesDept = new Department
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                Name = "Sales",
                Code = "SALES",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            
            var securityDept = new Department
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                Name = "Security",
                Code = "SEC",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await _context.Departments.AddRangeAsync(itDept, hrDept, salesDept, securityDept);

            // Seed Locations
            var hqLocation = new CompanyLocation
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                Name = "Headquarters",
                Address = "123 Tech Street, Silicon Valley, CA",
                Latitude = 37.7749,
                Longitude = -122.4194,
                RadiusMeters = 100,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var branchLocation = new CompanyLocation
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                Name = "Downtown Branch",
                Address = "456 Market Street, San Francisco, CA",
                Latitude = 37.7897,
                Longitude = -122.4000,
                RadiusMeters = 75,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var cairoLocation = new CompanyLocation
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                Name = "Cairo Office",
                Address = "Smart Village, Cairo, Egypt",
                Latitude = 30.0711,
                Longitude = 31.0199,
                RadiusMeters = 500,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await _context.CompanyLocations.AddRangeAsync(hqLocation, branchLocation, cairoLocation);

            // =============================================
            // SHIFTS - Reusable time templates
            // =============================================
            
            // Morning Shift (08:00 - 16:00) - With grace, no overtime
            var morningShift = new Shift
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                Name = "Morning Shift",
                Description = "Standard office hours 8 AM to 4 PM",
                StartTime = new TimeSpan(8, 0, 0),
                EndTime = new TimeSpan(16, 0, 0),
                IsOvernight = false,
                BreakDurationMinutes = 60,
                IsBreakPaid = false,
                IsFlexible = false,
                GraceEnabled = true,
                GracePeriodMinutes = 15,
                EarlyDepartureTrackingEnabled = true,
                EarlyDepartureThresholdMinutes = 30,
                OvertimeEnabled = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            // Day Shift (09:00 - 17:00) - With grace AND overtime
            var dayShift = new Shift
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                Name = "Day Shift",
                Description = "Standard 9-5 with overtime enabled",
                StartTime = new TimeSpan(9, 0, 0),
                EndTime = new TimeSpan(17, 0, 0),
                IsOvernight = false,
                BreakDurationMinutes = 60,
                IsBreakPaid = false,
                IsFlexible = false,
                GraceEnabled = true,
                GracePeriodMinutes = 10,
                EarlyDepartureTrackingEnabled = true,
                EarlyDepartureThresholdMinutes = 30,
                OvertimeEnabled = true,
                MinimumOvertimeMinutes = 30,
                OvertimeRateMultiplier = 1.5m,
                DoubleOvertimeRateMultiplier = 2.0m,
                MaxOvertimeMinutesPerDay = 240,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            // Evening Shift (16:00 - 00:00) - No grace, with overtime
            var eveningShift = new Shift
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                Name = "Evening Shift",
                Description = "4 PM to Midnight shift",
                StartTime = new TimeSpan(16, 0, 0),
                EndTime = new TimeSpan(0, 0, 0),
                IsOvernight = true,
                BreakDurationMinutes = 30,
                IsBreakPaid = true,
                IsFlexible = false,
                GraceEnabled = false,
                GracePeriodMinutes = 0,
                EarlyDepartureTrackingEnabled = true,
                EarlyDepartureThresholdMinutes = 15,
                OvertimeEnabled = true,
                MinimumOvertimeMinutes = 15,
                OvertimeRateMultiplier = 1.5m,
                DoubleOvertimeRateMultiplier = 2.0m,
                MaxOvertimeMinutesPerDay = 180,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            // Night Shift (00:00 - 08:00) - No grace, with overtime
            var nightShift = new Shift
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                Name = "Night Shift",
                Description = "Midnight to 8 AM security shift",
                StartTime = new TimeSpan(0, 0, 0),
                EndTime = new TimeSpan(8, 0, 0),
                IsOvernight = false,
                BreakDurationMinutes = 30,
                IsBreakPaid = true,
                IsFlexible = false,
                GraceEnabled = false,
                GracePeriodMinutes = 0,
                EarlyDepartureTrackingEnabled = true,
                EarlyDepartureThresholdMinutes = 15,
                OvertimeEnabled = true,
                MinimumOvertimeMinutes = 15,
                OvertimeRateMultiplier = 1.75m,  // Night premium
                DoubleOvertimeRateMultiplier = 2.5m,
                MaxOvertimeMinutesPerDay = 180,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            // Flexible Shift (Core hours 10:00 - 15:00)
            var flexibleShift = new Shift
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                Name = "Flexible Shift",
                Description = "Flexible hours with core time 10 AM - 3 PM",
                StartTime = new TimeSpan(7, 0, 0),
                EndTime = new TimeSpan(19, 0, 0),
                IsOvernight = false,
                BreakDurationMinutes = 60,
                IsBreakPaid = false,
                IsFlexible = true,
                CoreStartTime = new TimeSpan(10, 0, 0),
                CoreEndTime = new TimeSpan(15, 0, 0),
                FlexibleWindowMinutes = 120,
                GraceEnabled = true,
                GracePeriodMinutes = 30,
                EarlyDepartureTrackingEnabled = false,
                EarlyDepartureThresholdMinutes = 0,
                OvertimeEnabled = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            // 12-Hour Day Shift (06:00 - 18:00)
            var shift12HourDay = new Shift
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                Name = "12-Hour Day",
                Description = "12-hour day shift for security/factory",
                StartTime = new TimeSpan(6, 0, 0),
                EndTime = new TimeSpan(18, 0, 0),
                IsOvernight = false,
                BreakDurationMinutes = 60,
                IsBreakPaid = true,
                IsFlexible = false,
                GraceEnabled = true,
                GracePeriodMinutes = 5,
                EarlyDepartureTrackingEnabled = true,
                EarlyDepartureThresholdMinutes = 15,
                OvertimeEnabled = true,
                MinimumOvertimeMinutes = 30,
                OvertimeRateMultiplier = 1.5m,
                DoubleOvertimeRateMultiplier = 2.0m,
                MaxOvertimeMinutesPerDay = 120,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            // 12-Hour Night Shift (18:00 - 06:00)
            var shift12HourNight = new Shift
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                Name = "12-Hour Night",
                Description = "12-hour night shift for security/factory",
                StartTime = new TimeSpan(18, 0, 0),
                EndTime = new TimeSpan(6, 0, 0),
                IsOvernight = true,
                BreakDurationMinutes = 60,
                IsBreakPaid = true,
                IsFlexible = false,
                GraceEnabled = true,
                GracePeriodMinutes = 5,
                EarlyDepartureTrackingEnabled = true,
                EarlyDepartureThresholdMinutes = 15,
                OvertimeEnabled = true,
                MinimumOvertimeMinutes = 30,
                OvertimeRateMultiplier = 1.75m,
                DoubleOvertimeRateMultiplier = 2.5m,
                MaxOvertimeMinutesPerDay = 120,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await _context.Shifts.AddRangeAsync(morningShift, dayShift, eveningShift, nightShift, 
                flexibleShift, shift12HourDay, shift12HourNight);

            // Create password hash for "Password123!"
            var (passwordHash, passwordSalt) = HashPassword("Password123!");

            // Seed Employees
            var adminEmployee = new Employee
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                DepartmentId = itDept.Id,
                EmployeeCode = "ADM001",
                FirstName = "System",
                LastName = "Administrator",
                Email = "admin@techcorp.com",
                Phone = "+1-555-0101",
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                Role = UserRole.Admin,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var hrEmployee = new Employee
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                DepartmentId = hrDept.Id,
                EmployeeCode = "HR001",
                FirstName = "Sarah",
                LastName = "Johnson",
                Email = "hr@techcorp.com",
                Phone = "+1-555-0102",
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                Role = UserRole.HR,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var managerEmployee = new Employee
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                DepartmentId = salesDept.Id,
                EmployeeCode = "MGR001",
                FirstName = "Michael",
                LastName = "Smith",
                Email = "manager@techcorp.com",
                Phone = "+1-555-0103",
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                Role = UserRole.Manager,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var testEmployee = new Employee
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                DepartmentId = itDept.Id,
                EmployeeCode = "EMP001",
                FirstName = "John",
                LastName = "Doe",
                Email = "test@techcorp.com",
                Phone = "+1-555-0104",
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                Role = UserRole.Employee,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var securityEmployee = new Employee
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                DepartmentId = securityDept.Id,
                EmployeeCode = "SEC001",
                FirstName = "Ahmed",
                LastName = "Hassan",
                Email = "security@techcorp.com",
                Phone = "+1-555-0105",
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                Role = UserRole.Employee,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await _context.Employees.AddRangeAsync(adminEmployee, hrEmployee, managerEmployee, testEmployee, securityEmployee);
            await _context.SaveChangesAsync();

            // =============================================
            // WORK SCHEDULES - Sets which shift applies on which day
            // =============================================

            // Office Fixed Schedule (Mon-Fri, Day Shift)
            var officeSchedule = new WorkSchedule
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                Name = "Office Fixed Schedule",
                Description = "Standard office hours Monday to Friday",
                Code = "OFF-FIX",
                Type = ScheduleType.Fixed,
                DefaultGraceEnabled = true,
                DefaultGraceMinutes = 15,
                DefaultOvertimeEnabled = true,
                WorkDaysPerWeek = 5,
                WorkHoursPerWeek = 40,
                CreatedByEmployeeId = adminEmployee.Id,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            // Flexible WFH Schedule
            var wfhSchedule = new WorkSchedule
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                Name = "WFH Hybrid Schedule",
                Description = "Work from home with flexible hours",
                Code = "WFH-FLX",
                Type = ScheduleType.Flexible,
                DefaultGraceEnabled = true,
                DefaultGraceMinutes = 30,
                DefaultOvertimeEnabled = false,
                WorkDaysPerWeek = 5,
                WorkHoursPerWeek = 40,
                CreatedByEmployeeId = adminEmployee.Id,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            // Security 12x12 Rotating Schedule
            var securitySchedule = new WorkSchedule
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                Name = "Security 12x12 Schedule",
                Description = "12-hour rotating shifts for security",
                Code = "SEC-12",
                Type = ScheduleType.Rotating,
                RotationDays = 14,
                RotationStartDate = DateTime.Today,
                DefaultGraceEnabled = true,
                DefaultGraceMinutes = 5,
                DefaultOvertimeEnabled = true,
                WorkDaysPerWeek = 4,
                WorkHoursPerWeek = 48,
                CreatedByEmployeeId = adminEmployee.Id,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await _context.WorkSchedules.AddRangeAsync(officeSchedule, wfhSchedule, securitySchedule);
            await _context.SaveChangesAsync();

            // =============================================
            // WORK SCHEDULE DAYS - Define shifts per day
            // =============================================

            // Office Fixed Schedule Days (Mon-Fri = Day Shift, Sat-Sun = Off)
            var officeScheduleDays = new[]
            {
                new WorkScheduleDay { Id = Guid.NewGuid(), WorkScheduleId = officeSchedule.Id, DayOfWeek = 0, ShiftId = null, IsWorkDay = false, DayType = WorkDayType.OffDay, CreatedAt = DateTime.UtcNow }, // Sunday
                new WorkScheduleDay { Id = Guid.NewGuid(), WorkScheduleId = officeSchedule.Id, DayOfWeek = 1, ShiftId = dayShift.Id, IsWorkDay = true, DayType = WorkDayType.Regular, CreatedAt = DateTime.UtcNow }, // Monday
                new WorkScheduleDay { Id = Guid.NewGuid(), WorkScheduleId = officeSchedule.Id, DayOfWeek = 2, ShiftId = dayShift.Id, IsWorkDay = true, DayType = WorkDayType.Regular, CreatedAt = DateTime.UtcNow }, // Tuesday
                new WorkScheduleDay { Id = Guid.NewGuid(), WorkScheduleId = officeSchedule.Id, DayOfWeek = 3, ShiftId = dayShift.Id, IsWorkDay = true, DayType = WorkDayType.Regular, CreatedAt = DateTime.UtcNow }, // Wednesday
                new WorkScheduleDay { Id = Guid.NewGuid(), WorkScheduleId = officeSchedule.Id, DayOfWeek = 4, ShiftId = dayShift.Id, IsWorkDay = true, DayType = WorkDayType.Regular, CreatedAt = DateTime.UtcNow }, // Thursday
                new WorkScheduleDay { Id = Guid.NewGuid(), WorkScheduleId = officeSchedule.Id, DayOfWeek = 5, ShiftId = dayShift.Id, IsWorkDay = true, DayType = WorkDayType.Regular, CreatedAt = DateTime.UtcNow }, // Friday
                new WorkScheduleDay { Id = Guid.NewGuid(), WorkScheduleId = officeSchedule.Id, DayOfWeek = 6, ShiftId = null, IsWorkDay = false, DayType = WorkDayType.OffDay, CreatedAt = DateTime.UtcNow }  // Saturday
            };

            // WFH Schedule Days (Mon-Fri = Flexible Shift)
            var wfhScheduleDays = new[]
            {
                new WorkScheduleDay { Id = Guid.NewGuid(), WorkScheduleId = wfhSchedule.Id, DayOfWeek = 0, ShiftId = null, IsWorkDay = false, DayType = WorkDayType.OffDay, CreatedAt = DateTime.UtcNow },
                new WorkScheduleDay { Id = Guid.NewGuid(), WorkScheduleId = wfhSchedule.Id, DayOfWeek = 1, ShiftId = flexibleShift.Id, IsWorkDay = true, DayType = WorkDayType.Remote, CreatedAt = DateTime.UtcNow },
                new WorkScheduleDay { Id = Guid.NewGuid(), WorkScheduleId = wfhSchedule.Id, DayOfWeek = 2, ShiftId = flexibleShift.Id, IsWorkDay = true, DayType = WorkDayType.Remote, CreatedAt = DateTime.UtcNow },
                new WorkScheduleDay { Id = Guid.NewGuid(), WorkScheduleId = wfhSchedule.Id, DayOfWeek = 3, ShiftId = flexibleShift.Id, IsWorkDay = true, DayType = WorkDayType.Regular, Notes = "In-office day", CreatedAt = DateTime.UtcNow },
                new WorkScheduleDay { Id = Guid.NewGuid(), WorkScheduleId = wfhSchedule.Id, DayOfWeek = 4, ShiftId = flexibleShift.Id, IsWorkDay = true, DayType = WorkDayType.Remote, CreatedAt = DateTime.UtcNow },
                new WorkScheduleDay { Id = Guid.NewGuid(), WorkScheduleId = wfhSchedule.Id, DayOfWeek = 5, ShiftId = flexibleShift.Id, IsWorkDay = true, DayType = WorkDayType.Remote, CreatedAt = DateTime.UtcNow },
                new WorkScheduleDay { Id = Guid.NewGuid(), WorkScheduleId = wfhSchedule.Id, DayOfWeek = 6, ShiftId = null, IsWorkDay = false, DayType = WorkDayType.OffDay, CreatedAt = DateTime.UtcNow }
            };

            // Security 12x12 Schedule (alternating day/night shifts)
            var securityScheduleDays = new[]
            {
                new WorkScheduleDay { Id = Guid.NewGuid(), WorkScheduleId = securitySchedule.Id, DayOfWeek = 0, ShiftId = shift12HourDay.Id, IsWorkDay = true, DayType = WorkDayType.Regular, CreatedAt = DateTime.UtcNow },
                new WorkScheduleDay { Id = Guid.NewGuid(), WorkScheduleId = securitySchedule.Id, DayOfWeek = 1, ShiftId = shift12HourDay.Id, IsWorkDay = true, DayType = WorkDayType.Regular, CreatedAt = DateTime.UtcNow },
                new WorkScheduleDay { Id = Guid.NewGuid(), WorkScheduleId = securitySchedule.Id, DayOfWeek = 2, ShiftId = null, IsWorkDay = false, DayType = WorkDayType.OffDay, CreatedAt = DateTime.UtcNow },
                new WorkScheduleDay { Id = Guid.NewGuid(), WorkScheduleId = securitySchedule.Id, DayOfWeek = 3, ShiftId = null, IsWorkDay = false, DayType = WorkDayType.OffDay, CreatedAt = DateTime.UtcNow },
                new WorkScheduleDay { Id = Guid.NewGuid(), WorkScheduleId = securitySchedule.Id, DayOfWeek = 4, ShiftId = shift12HourNight.Id, IsWorkDay = true, DayType = WorkDayType.Regular, CreatedAt = DateTime.UtcNow },
                new WorkScheduleDay { Id = Guid.NewGuid(), WorkScheduleId = securitySchedule.Id, DayOfWeek = 5, ShiftId = shift12HourNight.Id, IsWorkDay = true, DayType = WorkDayType.Regular, CreatedAt = DateTime.UtcNow },
                new WorkScheduleDay { Id = Guid.NewGuid(), WorkScheduleId = securitySchedule.Id, DayOfWeek = 6, ShiftId = null, IsWorkDay = false, DayType = WorkDayType.OffDay, CreatedAt = DateTime.UtcNow }
            };

            await _context.WorkScheduleDays.AddRangeAsync(officeScheduleDays);
            await _context.WorkScheduleDays.AddRangeAsync(wfhScheduleDays);
            await _context.WorkScheduleDays.AddRangeAsync(securityScheduleDays);

            // =============================================
            // EMPLOYEE SCHEDULE ASSIGNMENTS
            // =============================================

            var scheduleAssignments = new[]
            {
                // Admin - Office Schedule
                new EmployeeScheduleAssignment
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = adminEmployee.Id,
                    WorkScheduleId = officeSchedule.Id,
                    StartDate = DateTime.Today.AddMonths(-6),
                    EndDate = null,
                    Priority = 0,
                    Reason = AssignmentReason.Initial,
                    AssignedByEmployeeId = adminEmployee.Id,
                    AssignedAt = DateTime.UtcNow,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                // HR - Office Schedule
                new EmployeeScheduleAssignment
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = hrEmployee.Id,
                    WorkScheduleId = officeSchedule.Id,
                    StartDate = DateTime.Today.AddMonths(-6),
                    EndDate = null,
                    Priority = 0,
                    Reason = AssignmentReason.Initial,
                    AssignedByEmployeeId = adminEmployee.Id,
                    AssignedAt = DateTime.UtcNow,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                // Manager - WFH Schedule
                new EmployeeScheduleAssignment
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = managerEmployee.Id,
                    WorkScheduleId = wfhSchedule.Id,
                    StartDate = DateTime.Today.AddMonths(-3),
                    EndDate = null,
                    Priority = 0,
                    Reason = AssignmentReason.EmployeeRequest,
                    Notes = "Approved for hybrid work arrangement",
                    AssignedByEmployeeId = adminEmployee.Id,
                    AssignedAt = DateTime.UtcNow,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                // Test Employee - Office Schedule
                new EmployeeScheduleAssignment
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = testEmployee.Id,
                    WorkScheduleId = officeSchedule.Id,
                    StartDate = DateTime.Today.AddMonths(-6),
                    EndDate = null,
                    Priority = 0,
                    Reason = AssignmentReason.Initial,
                    AssignedByEmployeeId = adminEmployee.Id,
                    AssignedAt = DateTime.UtcNow,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                // Security - 12x12 Schedule
                new EmployeeScheduleAssignment
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = securityEmployee.Id,
                    WorkScheduleId = securitySchedule.Id,
                    StartDate = DateTime.Today.AddMonths(-6),
                    EndDate = null,
                    Priority = 0,
                    Reason = AssignmentReason.Initial,
                    AssignedByEmployeeId = adminEmployee.Id,
                    AssignedAt = DateTime.UtcNow,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                }
            };

            await _context.EmployeeScheduleAssignments.AddRangeAsync(scheduleAssignments);

            // Assign locations to all employees
            var allEmployees = new[] { adminEmployee, hrEmployee, managerEmployee, testEmployee, securityEmployee };
            var allLocations = new[] { hqLocation, branchLocation, cairoLocation };
            
            foreach (var emp in allEmployees)
            {
                foreach (var loc in allLocations)
                {
                    await _context.EmployeeLocations.AddAsync(new EmployeeLocation
                    {
                        Id = Guid.NewGuid(),
                        EmployeeId = emp.Id,
                        CompanyLocationId = loc.Id,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("Database seeded successfully!");
            _logger.LogInformation("=============================================");
            _logger.LogInformation("TEST CREDENTIALS:");
            _logger.LogInformation("---------------------------------------------");
            _logger.LogInformation("ADMIN:    admin@techcorp.com / Password123!");
            _logger.LogInformation("HR:       hr@techcorp.com / Password123!");
            _logger.LogInformation("MANAGER:  manager@techcorp.com / Password123!");
            _logger.LogInformation("EMPLOYEE: test@techcorp.com / Password123!");
            _logger.LogInformation("SECURITY: security@techcorp.com / Password123!");
            _logger.LogInformation("=============================================");
            _logger.LogInformation("SHIFTS CREATED:");
            _logger.LogInformation("- Morning Shift (08:00-16:00) - Grace: 15min, No OT");
            _logger.LogInformation("- Day Shift (09:00-17:00) - Grace: 10min, OT: 1.5x");
            _logger.LogInformation("- Evening Shift (16:00-00:00) - No Grace, OT: 1.5x");
            _logger.LogInformation("- Night Shift (00:00-08:00) - No Grace, OT: 1.75x");
            _logger.LogInformation("- Flexible Shift (Core 10:00-15:00) - Grace: 30min");
            _logger.LogInformation("- 12-Hour Day (06:00-18:00) - Grace: 5min, OT: 1.5x");
            _logger.LogInformation("- 12-Hour Night (18:00-06:00) - Grace: 5min, OT: 1.75x");
            _logger.LogInformation("=============================================");
            _logger.LogInformation("SCHEDULES CREATED:");
            _logger.LogInformation("- Office Fixed Schedule (Mon-Fri Day Shift)");
            _logger.LogInformation("- WFH Hybrid Schedule (Flexible hours)");
            _logger.LogInformation("- Security 12x12 Schedule (Rotating)");
            _logger.LogInformation("=============================================");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while seeding the database");
            throw;
        }
    }

    private static (byte[] hash, byte[] salt) HashPassword(string password)
    {
        using var hmac = new HMACSHA512();
        var salt = hmac.Key;
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
        return (hash, salt);
    }
}
