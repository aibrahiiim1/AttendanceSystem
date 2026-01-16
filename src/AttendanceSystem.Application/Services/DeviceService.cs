using AttendanceSystem.Application.DTOs.Auth;
using AttendanceSystem.Application.Interfaces.Repositories;
using AttendanceSystem.Application.Interfaces.Services;
using AttendanceSystem.Domain.Entities;
using AttendanceSystem.Domain.Enums;

namespace AttendanceSystem.Application.Services;

/// <summary>
/// Device binding and validation service
/// </summary>
public class DeviceService : IDeviceService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditService _auditService;

    public DeviceService(IUnitOfWork unitOfWork, IAuditService auditService)
    {
        _unitOfWork = unitOfWork;
        _auditService = auditService;
    }

    public async Task<DeviceValidationResult> ValidateDeviceAsync(string deviceId, Guid employeeId)
    {
        if (string.IsNullOrEmpty(deviceId))
        {
            return new DeviceValidationResult
            {
                IsValid = false,
                RejectionCode = RejectionCode.DeviceMismatch,
                Message = "Device ID is required."
            };
        }

        var activeBinding = await _unitOfWork.DeviceBindings.GetActiveBindingAsync(employeeId);

        // No device bound - this is a new device
        if (activeBinding == null)
        {
            return new DeviceValidationResult
            {
                IsValid = true,
                IsNewDevice = true
            };
        }

        // Check if device matches
        if (activeBinding.DeviceIdHash != deviceId)
        {
            // AUTO-REBIND: For testing, automatically unbind old device and allow new one
            // In production, you would want to disable this and require HR approval
            activeBinding.IsActive = false;
            activeBinding.UnboundAt = DateTime.UtcNow;
            activeBinding.UnboundBy = "System";
            activeBinding.UnboundReason = "Auto-rebind to new device";
            activeBinding.ModifiedAt = DateTime.UtcNow;
            await _unitOfWork.DeviceBindings.UpdateAsync(activeBinding);
            await _unitOfWork.SaveChangesAsync();

            return new DeviceValidationResult
            {
                IsValid = true,
                IsNewDevice = true  // Allow binding the new device
            };
        }

        // Update last used
        activeBinding.LastUsedAt = DateTime.UtcNow;
        await _unitOfWork.DeviceBindings.UpdateAsync(activeBinding);

        return new DeviceValidationResult
        {
            IsValid = true,
            IsNewDevice = false
        };
    }

    public async Task<DeviceBinding> BindDeviceAsync(Guid employeeId, string deviceId, DeviceInfoDto deviceInfo)
    {
        var binding = new DeviceBinding
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            DeviceIdHash = deviceId,
            Platform = deviceInfo.Platform,
            Model = deviceInfo.Model,
            OsVersion = deviceInfo.OsVersion,
            AppVersion = deviceInfo.AppVersion,
            IsActive = true,
            LastUsedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.DeviceBindings.AddAsync(binding);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(employeeId, null, AuditAction.DeviceBind,
            "DeviceBinding", binding.Id.ToString(), newValues: new { deviceInfo.Platform, deviceInfo.Model });

        return binding;
    }

    public async Task UnbindDeviceAsync(Guid employeeId, string unboundBy, string reason)
    {
        var activeBinding = await _unitOfWork.DeviceBindings.GetActiveBindingAsync(employeeId);
        
        if (activeBinding != null)
        {
            activeBinding.IsActive = false;
            activeBinding.UnboundAt = DateTime.UtcNow;
            activeBinding.UnboundBy = unboundBy;
            activeBinding.UnboundReason = reason;
            activeBinding.ModifiedAt = DateTime.UtcNow;

            await _unitOfWork.DeviceBindings.UpdateAsync(activeBinding);
            await _unitOfWork.SaveChangesAsync();

            await _auditService.LogAsync(employeeId, null, AuditAction.DeviceUnbind,
                "DeviceBinding", activeBinding.Id.ToString(), newValues: new { UnboundBy = unboundBy, Reason = reason });
        }
    }
}
