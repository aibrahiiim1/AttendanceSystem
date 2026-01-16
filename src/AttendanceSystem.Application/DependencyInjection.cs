using AttendanceSystem.Application.Interfaces.Services;
using AttendanceSystem.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace AttendanceSystem.Application;

/// <summary>
/// Application layer dependency injection extension
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Register services
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAttendanceService, AttendanceService>();
        services.AddScoped<IScheduleService, ScheduleService>();
        services.AddScoped<IGeofenceService, GeofenceService>();
        services.AddScoped<IDeviceService, DeviceService>();
        services.AddScoped<ISecurityValidationService, SecurityValidationService>();
        services.AddScoped<IAuditService, AuditService>();

        return services;
    }
}
