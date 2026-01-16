namespace AttendanceSystem.Domain.Enums;

/// <summary>
/// Attendance status for a given day
/// </summary>
public enum AttendanceStatus
{
    NotClockedIn = 0,
    ClockedIn = 1,
    ClockedOut = 2,
    Absent = 3,
    OnLeave = 4,
    Holiday = 5
}

/// <summary>
/// Rejection codes for failed attendance attempts
/// </summary>
public enum RejectionCode
{
    None = 0,
    OutsideGeofence = 1,
    MockLocationDetected = 2,
    EmulatorDetected = 3,
    RootedDevice = 4,
    VpnDetected = 5,
    DeviceMismatch = 6,
    BiometricFailed = 7,
    LowAccuracy = 8,
    AlreadyClockedIn = 9,
    AlreadyClockedOut = 10,
    NoActiveClockin = 11,
    AccountLocked = 12,
    AccountInactive = 13,
    InvalidCredentials = 14,
    ShiftNotStarted = 15,
    ShiftEnded = 16,
    DeveloperOptionsEnabled = 17,
    UsbDebuggingEnabled = 18,
    NotClockedIn = 19,
    LocationNotAllowed = 20
}

/// <summary>
/// Security alert types
/// </summary>
public enum SecurityAlertType
{
    MockLocationDetected = 1,
    EmulatorDetected = 2,
    RootedDeviceDetected = 3,
    VpnDetected = 4,
    DeviceMismatch = 5,
    MultipleFailedLogins = 6,
    SuspiciousActivity = 7,
    UnauthorizedAccess = 8,
    DeveloperOptionsEnabled = 9,
    UsbDebuggingEnabled = 10
}

/// <summary>
/// Severity levels for security alerts
/// </summary>
public enum Severity
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}

/// <summary>
/// User roles in the system
/// </summary>
public enum UserRole
{
    Employee = 1,
    Manager = 2,
    HR = 3,
    Admin = 4
}

/// <summary>
/// Audit action types
/// </summary>
public enum AuditAction
{
    Create = 1,
    Update = 2,
    Delete = 3,
    Login = 4,
    Logout = 5,
    ClockIn = 6,
    ClockOut = 7,
    DeviceBind = 8,
    DeviceUnbind = 9,
    PasswordChange = 10,
    AccountLock = 11,
    AccountUnlock = 12,
    AlertResolved = 13
}
