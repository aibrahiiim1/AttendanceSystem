using AttendanceSystem.Application.DTOs.Attendance;
using AttendanceSystem.Application.Interfaces.Repositories;
using AttendanceSystem.Application.Interfaces.Services;
using AttendanceSystem.Application.Services;
using AttendanceSystem.Domain.Entities;
using AttendanceSystem.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using Xunit;

namespace AttendanceSystem.Tests.Unit;

/// <summary>
/// Unit tests for GeofenceService
/// </summary>
public class GeofenceServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly GeofenceService _geofenceService;

    public GeofenceServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _geofenceService = new GeofenceService(_unitOfWorkMock.Object);
    }

    [Fact]
    public void CalculateDistance_SamePoint_ReturnsZero()
    {
        // Arrange
        var lat = 30.0444;
        var lon = 31.2357;

        // Act
        var distance = _geofenceService.CalculateDistance(lat, lon, lat, lon);

        // Assert
        distance.Should().BeApproximately(0, 0.1);
    }

    [Fact]
    public void CalculateDistance_KnownPoints_ReturnsCorrectDistance()
    {
        // Arrange - Cairo to Giza (approximately 10km)
        var cairoLat = 30.0444;
        var cairoLon = 31.2357;
        var gizaLat = 30.0131;
        var gizaLon = 31.2089;

        // Act
        var distance = _geofenceService.CalculateDistance(cairoLat, cairoLon, gizaLat, gizaLon);

        // Assert - Should be roughly 4-5 km
        distance.Should().BeGreaterThan(3000).And.BeLessThan(6000);
    }

    [Fact]
    public async Task ValidateLocationAsync_WithinGeofence_ReturnsValid()
    {
        // Arrange
        var employeeId = Guid.NewGuid();
        var location = new CompanyLocation
        {
            Id = Guid.NewGuid(),
            Name = "Main Office",
            Latitude = 30.0444,
            Longitude = 31.2357,
            RadiusMeters = 100,
            IsActive = true
        };

        _unitOfWorkMock.Setup(x => x.CompanyLocations.GetEmployeeLocationsAsync(employeeId))
            .ReturnsAsync(new List<CompanyLocation> { location });

        // Act - User is at exact same coordinates
        var result = await _geofenceService.ValidateLocationAsync(
            employeeId, 30.0444, 31.2357, 10);

        // Assert
        result.IsWithinGeofence.Should().BeTrue();
        result.MatchedLocation.Should().NotBeNull();
        result.MatchedLocation!.Id.Should().Be(location.Id);
    }

    [Fact]
    public async Task ValidateLocationAsync_OutsideGeofence_ReturnsInvalid()
    {
        // Arrange
        var employeeId = Guid.NewGuid();
        var location = new CompanyLocation
        {
            Id = Guid.NewGuid(),
            Name = "Main Office",
            Latitude = 30.0444,
            Longitude = 31.2357,
            RadiusMeters = 100,
            IsActive = true
        };

        _unitOfWorkMock.Setup(x => x.CompanyLocations.GetEmployeeLocationsAsync(employeeId))
            .ReturnsAsync(new List<CompanyLocation> { location });

        // Act - User is far away
        var result = await _geofenceService.ValidateLocationAsync(
            employeeId, 30.0131, 31.2089, 10); // Giza coordinates

        // Assert
        result.IsWithinGeofence.Should().BeFalse();
        result.RejectionReason.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task ValidateLocationAsync_NoLocationsAssigned_ReturnsInvalid()
    {
        // Arrange
        var employeeId = Guid.NewGuid();

        _unitOfWorkMock.Setup(x => x.CompanyLocations.GetEmployeeLocationsAsync(employeeId))
            .ReturnsAsync(new List<CompanyLocation>());

        // Act
        var result = await _geofenceService.ValidateLocationAsync(
            employeeId, 30.0444, 31.2357, 10);

        // Assert
        result.IsWithinGeofence.Should().BeFalse();
        result.RejectionReason.Should().Contain("No locations assigned");
    }

    [Fact]
    public async Task ValidateLocationAsync_WithAccuracyBuffer_ReturnsValid()
    {
        // Arrange
        var employeeId = Guid.NewGuid();
        var location = new CompanyLocation
        {
            Id = Guid.NewGuid(),
            Name = "Main Office",
            Latitude = 30.0444,
            Longitude = 31.2357,
            RadiusMeters = 100,
            IsActive = true
        };

        _unitOfWorkMock.Setup(x => x.CompanyLocations.GetEmployeeLocationsAsync(employeeId))
            .ReturnsAsync(new List<CompanyLocation> { location });

        // Act - User is 120m away but has 30m accuracy, so effective radius is 130m
        // Need to calculate a point that's ~120m away
        var result = await _geofenceService.ValidateLocationAsync(
            employeeId, 30.0454, 31.2357, 30); // About 110m north

        // Assert
        result.IsWithinGeofence.Should().BeTrue();
    }
}

/// <summary>
/// Unit tests for SecurityValidationService
/// </summary>
public class SecurityValidationServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IConfiguration> _configMock;
    private readonly SecurityValidationService _securityService;

    public SecurityValidationServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _configMock = new Mock<IConfiguration>();

        _configMock.Setup(x => x.GetValue<bool>("Security:AllowEmulators", false)).Returns(false);
        _configMock.Setup(x => x.GetValue<bool>("Security:AllowRootedDevices", false)).Returns(false);
        _configMock.Setup(x => x.GetValue<bool>("Security:AllowVpn", false)).Returns(false);
        _configMock.Setup(x => x.GetValue<bool>("Security:RejectDeveloperOptions", false)).Returns(false);

        _unitOfWorkMock.Setup(x => x.SecurityAlerts.AddAsync(It.IsAny<SecurityAlert>()))
            .ReturnsAsync((SecurityAlert a) => a);
        _unitOfWorkMock.Setup(x => x.SaveChangesAsync()).ReturnsAsync(1);

        _securityService = new SecurityValidationService(_unitOfWorkMock.Object, _configMock.Object);
    }

    [Fact]
    public async Task ValidateSecurityChecksAsync_AllClear_ReturnsValid()
    {
        // Arrange
        var employeeId = Guid.NewGuid();
        var checks = new SecurityChecksDto
        {
            IsMockLocationEnabled = false,
            IsEmulator = false,
            IsRooted = false,
            IsVpnActive = false
        };

        // Act
        var result = await _securityService.ValidateSecurityChecksAsync(employeeId, checks);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateSecurityChecksAsync_MockLocationDetected_ReturnsInvalid()
    {
        // Arrange
        var employeeId = Guid.NewGuid();
        var checks = new SecurityChecksDto
        {
            IsMockLocationEnabled = true,
            IsEmulator = false,
            IsRooted = false,
            IsVpnActive = false
        };

        // Act
        var result = await _securityService.ValidateSecurityChecksAsync(employeeId, checks);

        // Assert
        result.IsValid.Should().BeFalse();
        result.RejectionCode.Should().Be(RejectionCode.MockLocationDetected);
    }

    [Fact]
    public async Task ValidateSecurityChecksAsync_EmulatorDetected_ReturnsInvalid()
    {
        // Arrange
        var employeeId = Guid.NewGuid();
        var checks = new SecurityChecksDto
        {
            IsMockLocationEnabled = false,
            IsEmulator = true,
            IsRooted = false,
            IsVpnActive = false
        };

        // Act
        var result = await _securityService.ValidateSecurityChecksAsync(employeeId, checks);

        // Assert
        result.IsValid.Should().BeFalse();
        result.RejectionCode.Should().Be(RejectionCode.EmulatorDetected);
    }

    [Fact]
    public async Task ValidateSecurityChecksAsync_RootDetected_ReturnsInvalid()
    {
        // Arrange
        var employeeId = Guid.NewGuid();
        var checks = new SecurityChecksDto
        {
            IsMockLocationEnabled = false,
            IsEmulator = false,
            IsRooted = true,
            IsVpnActive = false
        };

        // Act
        var result = await _securityService.ValidateSecurityChecksAsync(employeeId, checks);

        // Assert
        result.IsValid.Should().BeFalse();
        result.RejectionCode.Should().Be(RejectionCode.RootedDevice);
    }

    [Fact]
    public async Task ValidateSecurityChecksAsync_VpnDetected_ReturnsInvalid()
    {
        // Arrange
        var employeeId = Guid.NewGuid();
        var checks = new SecurityChecksDto
        {
            IsMockLocationEnabled = false,
            IsEmulator = false,
            IsRooted = false,
            IsVpnActive = true
        };

        // Act
        var result = await _securityService.ValidateSecurityChecksAsync(employeeId, checks);

        // Assert
        result.IsValid.Should().BeFalse();
        result.RejectionCode.Should().Be(RejectionCode.VpnDetected);
    }

    [Fact]
    public async Task ValidateSecurityChecksAsync_CreatesSecurityAlert_WhenIssueDetected()
    {
        // Arrange
        var employeeId = Guid.NewGuid();
        var checks = new SecurityChecksDto
        {
            IsMockLocationEnabled = true,
            IsEmulator = false,
            IsRooted = false,
            IsVpnActive = false
        };

        // Act
        await _securityService.ValidateSecurityChecksAsync(employeeId, checks, "192.168.1.1");

        // Assert
        _unitOfWorkMock.Verify(x => x.SecurityAlerts.AddAsync(It.Is<SecurityAlert>(
            a => a.EmployeeId == employeeId && 
                 a.AlertType == SecurityAlertType.MockLocationDetected &&
                 a.Severity == Severity.Critical)), Times.Once);
    }
}

/// <summary>
/// Unit tests for DeviceService
/// </summary>
public class DeviceServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IAuditService> _auditServiceMock;
    private readonly DeviceService _deviceService;

    public DeviceServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _auditServiceMock = new Mock<IAuditService>();

        _deviceService = new DeviceService(_unitOfWorkMock.Object, _auditServiceMock.Object);
    }

    [Fact]
    public async Task ValidateDeviceAsync_NoBinding_ReturnsNewDevice()
    {
        // Arrange
        var employeeId = Guid.NewGuid();
        var deviceId = "test-device-id";

        _unitOfWorkMock.Setup(x => x.DeviceBindings.GetActiveBindingAsync(employeeId))
            .ReturnsAsync((DeviceBinding?)null);

        // Act
        var result = await _deviceService.ValidateDeviceAsync(deviceId, employeeId);

        // Assert
        result.IsValid.Should().BeTrue();
        result.IsNewDevice.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateDeviceAsync_MatchingDevice_ReturnsValid()
    {
        // Arrange
        var employeeId = Guid.NewGuid();
        var deviceId = "test-device-id";
        var binding = new DeviceBinding
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            DeviceIdHash = deviceId,
            IsActive = true
        };

        _unitOfWorkMock.Setup(x => x.DeviceBindings.GetActiveBindingAsync(employeeId))
            .ReturnsAsync(binding);
        _unitOfWorkMock.Setup(x => x.DeviceBindings.UpdateAsync(It.IsAny<DeviceBinding>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _deviceService.ValidateDeviceAsync(deviceId, employeeId);

        // Assert
        result.IsValid.Should().BeTrue();
        result.IsNewDevice.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateDeviceAsync_DifferentDevice_ReturnsInvalid()
    {
        // Arrange
        var employeeId = Guid.NewGuid();
        var deviceId = "new-device-id";
        var binding = new DeviceBinding
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            DeviceIdHash = "old-device-id",
            IsActive = true
        };

        _unitOfWorkMock.Setup(x => x.DeviceBindings.GetActiveBindingAsync(employeeId))
            .ReturnsAsync(binding);

        // Act
        var result = await _deviceService.ValidateDeviceAsync(deviceId, employeeId);

        // Assert
        result.IsValid.Should().BeFalse();
        result.RejectionCode.Should().Be(RejectionCode.DeviceMismatch);
    }

    [Fact]
    public async Task ValidateDeviceAsync_EmptyDeviceId_ReturnsInvalid()
    {
        // Arrange
        var employeeId = Guid.NewGuid();

        // Act
        var result = await _deviceService.ValidateDeviceAsync("", employeeId);

        // Assert
        result.IsValid.Should().BeFalse();
        result.RejectionCode.Should().Be(RejectionCode.DeviceMismatch);
    }
}

/// <summary>
/// Unit tests for TokenService
/// </summary>
public class TokenServiceTests
{
    [Fact]
    public void GenerateRefreshToken_ReturnsBase64String()
    {
        // Arrange
        var configMock = new Mock<IConfiguration>();
        configMock.Setup(x => x["Jwt:SecretKey"]).Returns("TestSecretKeyThatIsAtLeast32CharactersLong!");
        configMock.Setup(x => x["Jwt:Issuer"]).Returns("TestIssuer");
        configMock.Setup(x => x["Jwt:Audience"]).Returns("TestAudience");

        var tokenService = new Infrastructure.Services.TokenService(configMock.Object);

        // Act
        var token = tokenService.GenerateRefreshToken();

        // Assert
        token.Should().NotBeNullOrEmpty();
        Action act = () => Convert.FromBase64String(token);
        act.Should().NotThrow();
    }

    [Fact]
    public void HashToken_SameInput_ReturnsSameHash()
    {
        // Arrange
        var configMock = new Mock<IConfiguration>();
        configMock.Setup(x => x["Jwt:SecretKey"]).Returns("TestSecretKeyThatIsAtLeast32CharactersLong!");
        configMock.Setup(x => x["Jwt:Issuer"]).Returns("TestIssuer");
        configMock.Setup(x => x["Jwt:Audience"]).Returns("TestAudience");

        var tokenService = new Infrastructure.Services.TokenService(configMock.Object);
        var token = "test-token-value";

        // Act
        var hash1 = tokenService.HashToken(token);
        var hash2 = tokenService.HashToken(token);

        // Assert
        hash1.Should().Be(hash2);
    }

    [Fact]
    public void HashToken_DifferentInput_ReturnsDifferentHash()
    {
        // Arrange
        var configMock = new Mock<IConfiguration>();
        configMock.Setup(x => x["Jwt:SecretKey"]).Returns("TestSecretKeyThatIsAtLeast32CharactersLong!");
        configMock.Setup(x => x["Jwt:Issuer"]).Returns("TestIssuer");
        configMock.Setup(x => x["Jwt:Audience"]).Returns("TestAudience");

        var tokenService = new Infrastructure.Services.TokenService(configMock.Object);

        // Act
        var hash1 = tokenService.HashToken("token1");
        var hash2 = tokenService.HashToken("token2");

        // Assert
        hash1.Should().NotBe(hash2);
    }
}
