using AttendanceSystem.Application.Interfaces.Repositories;
using AttendanceSystem.Application.Interfaces.Services;
using AttendanceSystem.Infrastructure.Data;
using AttendanceSystem.Infrastructure.Repositories;
using AttendanceSystem.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AttendanceSystem.Infrastructure;

/// <summary>
/// Infrastructure layer dependency injection extension
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // ALWAYS use SQLite for simplicity and portability
        // The database file will be created in the app directory
        const string sqliteConnectionString = "Data Source=attendance.db";
        
        services.AddDbContext<AttendanceDbContext>(options =>
        {
            options.UseSqlite(sqliteConnectionString);
        });

        // Unit of Work
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Token Service
        services.AddScoped<ITokenService, TokenService>();

        // Database Seeder
        services.AddScoped<DatabaseSeeder>();

        return services;
    }
}
