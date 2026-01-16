using System.Security.Cryptography;
using System.Text;
using AttendanceSystem.Application.DTOs.Auth;
using AttendanceSystem.Application.Interfaces.Repositories;
using AttendanceSystem.Application.Interfaces.Services;
using AttendanceSystem.Domain.Entities;
using AttendanceSystem.Domain.Enums;
using Microsoft.Extensions.Configuration;

namespace AttendanceSystem.Application.Services;

/// <summary>
/// Authentication service implementation
/// </summary>
public class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITokenService _tokenService;
    private readonly IAuditService _auditService;
    private readonly IDeviceService _deviceService;
    private readonly IConfiguration _configuration;

    public AuthService(
        IUnitOfWork unitOfWork,
        ITokenService tokenService,
        IAuditService auditService,
        IDeviceService deviceService,
        IConfiguration configuration)
    {
        _unitOfWork = unitOfWork;
        _tokenService = tokenService;
        _auditService = auditService;
        _deviceService = deviceService;
        _configuration = configuration;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, string ipAddress)
    {
        // Get employee by email
        var employee = await _unitOfWork.Employees.GetByEmailAsync(request.Email);
        
        if (employee == null)
        {
            return new LoginResponse
            {
                Success = false,
                ErrorCode = "INVALID_CREDENTIALS",
                ErrorMessage = "Invalid email or password"
            };
        }

        // Check if account is active
        if (!employee.IsActive)
        {
            return new LoginResponse
            {
                Success = false,
                ErrorCode = "ACCOUNT_INACTIVE",
                ErrorMessage = "Your account has been deactivated. Contact HR."
            };
        }

        // Check if account is locked
        if (employee.IsLocked && employee.LockoutEnd > DateTime.UtcNow)
        {
            var remainingMinutes = (int)(employee.LockoutEnd.Value - DateTime.UtcNow).TotalMinutes;
            return new LoginResponse
            {
                Success = false,
                ErrorCode = "ACCOUNT_LOCKED",
                ErrorMessage = $"Account is locked. Try again in {remainingMinutes} minutes."
            };
        }

        // Reset lockout if expired
        if (employee.IsLocked && employee.LockoutEnd <= DateTime.UtcNow)
        {
            employee.IsLocked = false;
            employee.LockoutEnd = null;
            employee.FailedLoginAttempts = 0;
        }

        // Verify password
        if (!VerifyPassword(request.Password, employee.PasswordHash, employee.PasswordSalt))
        {
            await HandleFailedLoginAsync(employee, ipAddress);
            return new LoginResponse
            {
                Success = false,
                ErrorCode = "INVALID_CREDENTIALS",
                ErrorMessage = "Invalid email or password"
            };
        }

        // Validate device
        var deviceResult = await _deviceService.ValidateDeviceAsync(request.DeviceId, employee.Id);
        if (!deviceResult.IsValid)
        {
            return new LoginResponse
            {
                Success = false,
                ErrorCode = deviceResult.RejectionCode?.ToString() ?? "DEVICE_ERROR",
                ErrorMessage = deviceResult.Message ?? "Device validation failed"
            };
        }

        // Bind device if new
        if (deviceResult.IsNewDevice && request.DeviceInfo != null)
        {
            await _deviceService.BindDeviceAsync(employee.Id, request.DeviceId, request.DeviceInfo);
        }

        // Generate tokens
        var accessToken = _tokenService.GenerateAccessToken(employee);
        var refreshToken = _tokenService.GenerateRefreshToken();
        var refreshTokenHash = _tokenService.HashToken(refreshToken);

        // Save refresh token
        var refreshTokenEntity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            EmployeeId = employee.Id,
            TokenHash = refreshTokenHash,
            ExpiresAt = DateTime.UtcNow.AddDays(_configuration.GetValue<int>("Jwt:RefreshTokenExpirationDays", 7)),
            CreatedAt = DateTime.UtcNow,
            CreatedByIp = ipAddress
        };
        await _unitOfWork.RefreshTokens.AddAsync(refreshTokenEntity);

        // Update employee login info
        employee.LastLoginAt = DateTime.UtcNow;
        employee.FailedLoginAttempts = 0;
        await _unitOfWork.Employees.UpdateAsync(employee);
        await _unitOfWork.SaveChangesAsync();

        // Audit log
        await _auditService.LogAsync(employee.Id, employee.Email, AuditAction.Login, 
            "Employee", employee.Id.ToString(), ipAddress: ipAddress);

        return new LoginResponse
        {
            Success = true,
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = _configuration.GetValue<int>("Jwt:AccessTokenExpirationMinutes", 60) * 60,
            Employee = new EmployeeDto
            {
                Id = employee.Id,
                EmployeeCode = employee.EmployeeCode,
                FirstName = employee.FirstName,
                LastName = employee.LastName,
                FullName = employee.FullName,
                Email = employee.Email,
                Phone = employee.Phone,
                Department = employee.Department?.Name ?? "",
                Company = employee.Company?.Name ?? "",
                Role = employee.Role.ToString()
            }
        };
    }

    public async Task<RefreshTokenResponse> RefreshTokenAsync(RefreshTokenRequest request, string ipAddress)
    {
        var tokenHash = _tokenService.HashToken(request.RefreshToken);
        var storedToken = await _unitOfWork.RefreshTokens.GetByTokenHashAsync(tokenHash);

        if (storedToken == null || !storedToken.IsActive)
        {
            return new RefreshTokenResponse
            {
                Success = false,
                ErrorCode = "INVALID_REFRESH_TOKEN",
                ErrorMessage = "Refresh token is invalid or expired"
            };
        }

        var employee = await _unitOfWork.Employees.GetByIdAsync(storedToken.EmployeeId);
        if (employee == null || !employee.IsActive)
        {
            return new RefreshTokenResponse
            {
                Success = false,
                ErrorCode = "ACCOUNT_INVALID",
                ErrorMessage = "Account not found or inactive"
            };
        }

        // Revoke old token
        await _unitOfWork.RefreshTokens.RevokeAsync(storedToken.Id, ipAddress);

        // Generate new tokens
        var accessToken = _tokenService.GenerateAccessToken(employee);
        var newRefreshToken = _tokenService.GenerateRefreshToken();
        var newRefreshTokenHash = _tokenService.HashToken(newRefreshToken);

        // Save new refresh token
        var refreshTokenEntity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            EmployeeId = employee.Id,
            TokenHash = newRefreshTokenHash,
            ExpiresAt = DateTime.UtcNow.AddDays(_configuration.GetValue<int>("Jwt:RefreshTokenExpirationDays", 7)),
            CreatedAt = DateTime.UtcNow,
            CreatedByIp = ipAddress
        };
        await _unitOfWork.RefreshTokens.AddAsync(refreshTokenEntity);

        // Update replaced token
        storedToken.ReplacedByToken = newRefreshTokenHash;
        await _unitOfWork.RefreshTokens.UpdateAsync(storedToken);
        await _unitOfWork.SaveChangesAsync();

        return new RefreshTokenResponse
        {
            Success = true,
            AccessToken = accessToken,
            RefreshToken = newRefreshToken,
            ExpiresIn = _configuration.GetValue<int>("Jwt:AccessTokenExpirationMinutes", 60) * 60
        };
    }

    public async Task LogoutAsync(string refreshToken, string ipAddress)
    {
        var tokenHash = _tokenService.HashToken(refreshToken);
        var storedToken = await _unitOfWork.RefreshTokens.GetByTokenHashAsync(tokenHash);

        if (storedToken != null)
        {
            await _unitOfWork.RefreshTokens.RevokeAsync(storedToken.Id, ipAddress);
            await _unitOfWork.SaveChangesAsync();

            await _auditService.LogAsync(storedToken.EmployeeId, null, AuditAction.Logout,
                "RefreshToken", storedToken.Id.ToString(), ipAddress: ipAddress);
        }
    }

    private async Task HandleFailedLoginAsync(Employee employee, string ipAddress)
    {
        var maxAttempts = _configuration.GetValue<int>("Security:MaxLoginAttempts", 5);
        var lockoutMinutes = _configuration.GetValue<int>("Security:LockoutDurationMinutes", 30);

        employee.FailedLoginAttempts++;

        if (employee.FailedLoginAttempts >= maxAttempts)
        {
            employee.IsLocked = true;
            employee.LockoutEnd = DateTime.UtcNow.AddMinutes(lockoutMinutes);
            
            await _auditService.LogAsync(employee.Id, employee.Email, AuditAction.AccountLock,
                "Employee", employee.Id.ToString(), ipAddress: ipAddress);
        }

        await _unitOfWork.Employees.UpdateAsync(employee);
        await _unitOfWork.SaveChangesAsync();
    }

    private static bool VerifyPassword(string password, byte[] storedHash, byte[] storedSalt)
    {
        using var hmac = new HMACSHA512(storedSalt);
        var computedHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
        return computedHash.SequenceEqual(storedHash);
    }

    public static (byte[] hash, byte[] salt) HashPassword(string password)
    {
        using var hmac = new HMACSHA512();
        var salt = hmac.Key;
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
        return (hash, salt);
    }
}
