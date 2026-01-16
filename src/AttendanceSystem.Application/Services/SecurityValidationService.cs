using AttendanceSystem.Application.DTOs.Attendance;
using AttendanceSystem.Application.Interfaces.Repositories;
using AttendanceSystem.Application.Interfaces.Services;
using AttendanceSystem.Domain.Entities;
using AttendanceSystem.Domain.Enums;
using Microsoft.Extensions.Configuration;

namespace AttendanceSystem.Application.Services;

/// <summary>
/// Security validation service for fraud detection
/// </summary>
public class SecurityValidationService : ISecurityValidationService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IConfiguration _configuration;

    public SecurityValidationService(IUnitOfWork unitOfWork, IConfiguration configuration)
    {
        _unitOfWork = unitOfWork;
        _configuration = configuration;
    }

    public async Task<SecurityValidationResult> ValidateSecurityChecksAsync(Guid employeeId, SecurityChecksDto checks, string? ipAddress = null)
    {
        var allowEmulators = _configuration.GetValue<bool>("Security:AllowEmulators", false);
        var allowRootedDevices = _configuration.GetValue<bool>("Security:AllowRootedDevices", false);
        var allowVpn = _configuration.GetValue<bool>("Security:AllowVpn", false);

        // Check mock location - CRITICAL
        if (checks.IsMockLocationEnabled)
        {
            await CreateSecurityAlertAsync(employeeId, SecurityAlertType.MockLocationDetected, 
                Severity.Critical, "Mock location detected during attendance attempt", ipAddress);
            
            return new SecurityValidationResult
            {
                IsValid = false,
                RejectionCode = RejectionCode.MockLocationDetected,
                Message = "Mock location detected. Please disable mock location settings."
            };
        }

        // Check emulator - CRITICAL
        if (checks.IsEmulator && !allowEmulators)
        {
            await CreateSecurityAlertAsync(employeeId, SecurityAlertType.EmulatorDetected,
                Severity.Critical, "Emulator detected during attendance attempt", ipAddress);

            return new SecurityValidationResult
            {
                IsValid = false,
                RejectionCode = RejectionCode.EmulatorDetected,
                Message = "Emulator detected. Please use a physical device."
            };
        }

        // Check root/jailbreak - HIGH
        if (checks.IsRooted && !allowRootedDevices)
        {
            await CreateSecurityAlertAsync(employeeId, SecurityAlertType.RootedDeviceDetected,
                Severity.High, "Rooted/jailbroken device detected during attendance attempt", ipAddress);

            return new SecurityValidationResult
            {
                IsValid = false,
                RejectionCode = RejectionCode.RootedDevice,
                Message = "Rooted/jailbroken device detected. Please use an unmodified device."
            };
        }

        // Check VPN - MEDIUM
        if (checks.IsVpnActive && !allowVpn)
        {
            await CreateSecurityAlertAsync(employeeId, SecurityAlertType.VpnDetected,
                Severity.Medium, "VPN detected during attendance attempt", ipAddress);

            return new SecurityValidationResult
            {
                IsValid = false,
                RejectionCode = RejectionCode.VpnDetected,
                Message = "VPN detected. Please disconnect VPN and try again."
            };
        }

        // Check developer options - LOW (warning only in some configurations)
        if (checks.IsDeveloperOptionsEnabled)
        {
            await CreateSecurityAlertAsync(employeeId, SecurityAlertType.DeveloperOptionsEnabled,
                Severity.Low, "Developer options enabled during attendance attempt", ipAddress);
            
            // Optionally reject based on configuration
            var rejectDeveloperOptions = _configuration.GetValue<bool>("Security:RejectDeveloperOptions", false);
            if (rejectDeveloperOptions)
            {
                return new SecurityValidationResult
                {
                    IsValid = false,
                    RejectionCode = RejectionCode.DeveloperOptionsEnabled,
                    Message = "Developer options are enabled. Please disable them."
                };
            }
        }

        return new SecurityValidationResult
        {
            IsValid = true
        };
    }

    private async Task CreateSecurityAlertAsync(Guid employeeId, SecurityAlertType alertType, 
        Severity severity, string message, string? ipAddress)
    {
        var alert = new SecurityAlert
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            AlertType = alertType,
            Severity = severity,
            Message = message,
            IpAddress = ipAddress,
            IsResolved = false,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.SecurityAlerts.AddAsync(alert);
        await _unitOfWork.SaveChangesAsync();
    }
}
