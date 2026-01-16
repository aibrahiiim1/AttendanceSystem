-- =============================================
-- Attendance System Database Schema
-- SQL Server 2019+
-- =============================================

-- Create Database (run separately if needed)
-- CREATE DATABASE AttendanceSystem;
-- GO
-- USE AttendanceSystem;
-- GO

-- =============================================
-- TABLES
-- =============================================

-- Companies Table
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Companies' AND xtype='U')
CREATE TABLE Companies (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    Name NVARCHAR(200) NOT NULL,
    Code NVARCHAR(50) NOT NULL,
    Address NVARCHAR(500) NULL,
    Phone NVARCHAR(50) NULL,
    Email NVARCHAR(200) NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    ModifiedAt DATETIME2 NULL,
    CONSTRAINT UQ_Companies_Code UNIQUE (Code)
);
GO

-- Departments Table
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Departments' AND xtype='U')
CREATE TABLE Departments (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    CompanyId UNIQUEIDENTIFIER NOT NULL,
    Name NVARCHAR(200) NOT NULL,
    Code NVARCHAR(50) NOT NULL,
    Description NVARCHAR(500) NULL,
    ManagerId UNIQUEIDENTIFIER NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    ModifiedAt DATETIME2 NULL,
    CONSTRAINT FK_Departments_Companies FOREIGN KEY (CompanyId) REFERENCES Companies(Id),
    CONSTRAINT UQ_Departments_CompanyCode UNIQUE (CompanyId, Code)
);
GO

-- Employees Table
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Employees' AND xtype='U')
CREATE TABLE Employees (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    CompanyId UNIQUEIDENTIFIER NOT NULL,
    DepartmentId UNIQUEIDENTIFIER NOT NULL,
    EmployeeCode NVARCHAR(50) NOT NULL,
    FirstName NVARCHAR(100) NOT NULL,
    LastName NVARCHAR(100) NOT NULL,
    Email NVARCHAR(200) NOT NULL,
    Phone NVARCHAR(50) NULL,
    PasswordHash VARBINARY(MAX) NOT NULL,
    PasswordSalt VARBINARY(MAX) NOT NULL,
    Role INT NOT NULL DEFAULT 1, -- 1=Employee, 2=Manager, 3=HR, 4=Admin
    IsActive BIT NOT NULL DEFAULT 1,
    IsLocked BIT NOT NULL DEFAULT 0,
    FailedLoginAttempts INT NOT NULL DEFAULT 0,
    LockoutEnd DATETIME2 NULL,
    LastLoginAt DATETIME2 NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    ModifiedAt DATETIME2 NULL,
    CONSTRAINT FK_Employees_Companies FOREIGN KEY (CompanyId) REFERENCES Companies(Id),
    CONSTRAINT FK_Employees_Departments FOREIGN KEY (DepartmentId) REFERENCES Departments(Id),
    CONSTRAINT UQ_Employees_Email UNIQUE (Email),
    CONSTRAINT UQ_Employees_CompanyCode UNIQUE (CompanyId, EmployeeCode)
);
GO

-- Add Manager FK to Departments
ALTER TABLE Departments ADD CONSTRAINT FK_Departments_Manager FOREIGN KEY (ManagerId) REFERENCES Employees(Id);
GO

-- Company Locations Table
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='CompanyLocations' AND xtype='U')
CREATE TABLE CompanyLocations (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    CompanyId UNIQUEIDENTIFIER NOT NULL,
    Name NVARCHAR(200) NOT NULL,
    Address NVARCHAR(500) NULL,
    Latitude DECIMAL(10, 7) NOT NULL,
    Longitude DECIMAL(10, 7) NOT NULL,
    RadiusMeters INT NOT NULL DEFAULT 100,
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    ModifiedAt DATETIME2 NULL,
    CONSTRAINT FK_CompanyLocations_Companies FOREIGN KEY (CompanyId) REFERENCES Companies(Id)
);
GO

-- Employee Locations (Many-to-Many)
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='EmployeeLocations' AND xtype='U')
CREATE TABLE EmployeeLocations (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    EmployeeId UNIQUEIDENTIFIER NOT NULL,
    LocationId UNIQUEIDENTIFIER NOT NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    ModifiedAt DATETIME2 NULL,
    CONSTRAINT FK_EmployeeLocations_Employees FOREIGN KEY (EmployeeId) REFERENCES Employees(Id) ON DELETE CASCADE,
    CONSTRAINT FK_EmployeeLocations_Locations FOREIGN KEY (LocationId) REFERENCES CompanyLocations(Id) ON DELETE CASCADE,
    CONSTRAINT UQ_EmployeeLocations UNIQUE (EmployeeId, LocationId)
);
GO

-- Shifts Table
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Shifts' AND xtype='U')
CREATE TABLE Shifts (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    CompanyId UNIQUEIDENTIFIER NOT NULL,
    Name NVARCHAR(100) NOT NULL,
    StartTime TIME NOT NULL,
    EndTime TIME NOT NULL,
    GraceMinutes INT NOT NULL DEFAULT 15,
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    ModifiedAt DATETIME2 NULL,
    CONSTRAINT FK_Shifts_Companies FOREIGN KEY (CompanyId) REFERENCES Companies(Id)
);
GO

-- Employee Shifts (Many-to-Many)
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='EmployeeShifts' AND xtype='U')
CREATE TABLE EmployeeShifts (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    EmployeeId UNIQUEIDENTIFIER NOT NULL,
    ShiftId UNIQUEIDENTIFIER NOT NULL,
    EffectiveFrom DATE NOT NULL,
    EffectiveTo DATE NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    ModifiedAt DATETIME2 NULL,
    CONSTRAINT FK_EmployeeShifts_Employees FOREIGN KEY (EmployeeId) REFERENCES Employees(Id) ON DELETE CASCADE,
    CONSTRAINT FK_EmployeeShifts_Shifts FOREIGN KEY (ShiftId) REFERENCES Shifts(Id) ON DELETE CASCADE
);
GO

-- Device Bindings Table
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='DeviceBindings' AND xtype='U')
CREATE TABLE DeviceBindings (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    EmployeeId UNIQUEIDENTIFIER NOT NULL,
    DeviceIdHash NVARCHAR(256) NOT NULL,
    Platform NVARCHAR(50) NULL,
    Model NVARCHAR(100) NULL,
    OsVersion NVARCHAR(50) NULL,
    AppVersion NVARCHAR(50) NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    LastUsedAt DATETIME2 NULL,
    UnboundAt DATETIME2 NULL,
    UnboundBy NVARCHAR(200) NULL,
    UnboundReason NVARCHAR(500) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    ModifiedAt DATETIME2 NULL,
    CONSTRAINT FK_DeviceBindings_Employees FOREIGN KEY (EmployeeId) REFERENCES Employees(Id) ON DELETE CASCADE
);
GO

CREATE INDEX IX_DeviceBindings_DeviceIdHash ON DeviceBindings(DeviceIdHash);
CREATE INDEX IX_DeviceBindings_EmployeeActive ON DeviceBindings(EmployeeId, IsActive);
GO

-- Refresh Tokens Table
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='RefreshTokens' AND xtype='U')
CREATE TABLE RefreshTokens (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    EmployeeId UNIQUEIDENTIFIER NOT NULL,
    TokenHash NVARCHAR(256) NOT NULL,
    ExpiresAt DATETIME2 NOT NULL,
    IsRevoked BIT NOT NULL DEFAULT 0,
    RevokedAt DATETIME2 NULL,
    RevokedByIp NVARCHAR(50) NULL,
    ReplacedByToken NVARCHAR(256) NULL,
    CreatedByIp NVARCHAR(50) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    ModifiedAt DATETIME2 NULL,
    CONSTRAINT FK_RefreshTokens_Employees FOREIGN KEY (EmployeeId) REFERENCES Employees(Id) ON DELETE CASCADE,
    CONSTRAINT UQ_RefreshTokens_TokenHash UNIQUE (TokenHash)
);
GO

-- Attendance Logs Table
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='AttendanceLogs' AND xtype='U')
CREATE TABLE AttendanceLogs (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    EmployeeId UNIQUEIDENTIFIER NOT NULL,
    AttendanceDate DATE NOT NULL,
    ClockInTime DATETIME2 NULL,
    ClockInLatitude DECIMAL(10, 7) NULL,
    ClockInLongitude DECIMAL(10, 7) NULL,
    ClockInAccuracy FLOAT NULL,
    ClockInLocationId UNIQUEIDENTIFIER NULL,
    ClockInDeviceId NVARCHAR(256) NULL,
    ClockInIpAddress NVARCHAR(50) NULL,
    ClockOutTime DATETIME2 NULL,
    ClockOutLatitude DECIMAL(10, 7) NULL,
    ClockOutLongitude DECIMAL(10, 7) NULL,
    ClockOutAccuracy FLOAT NULL,
    ClockOutLocationId UNIQUEIDENTIFIER NULL,
    ClockOutDeviceId NVARCHAR(256) NULL,
    ClockOutIpAddress NVARCHAR(50) NULL,
    Status INT NOT NULL DEFAULT 0, -- 0=NotClockedIn, 1=ClockedIn, 2=ClockedOut, 3=Absent, 4=OnLeave, 5=Holiday
    IsLate BIT NOT NULL DEFAULT 0,
    LateMinutes INT NOT NULL DEFAULT 0,
    IsEarlyDeparture BIT NOT NULL DEFAULT 0,
    EarlyDepartureMinutes INT NOT NULL DEFAULT 0,
    Notes NVARCHAR(500) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    ModifiedAt DATETIME2 NULL,
    CONSTRAINT FK_AttendanceLogs_Employees FOREIGN KEY (EmployeeId) REFERENCES Employees(Id) ON DELETE CASCADE,
    CONSTRAINT FK_AttendanceLogs_ClockInLocation FOREIGN KEY (ClockInLocationId) REFERENCES CompanyLocations(Id),
    CONSTRAINT FK_AttendanceLogs_ClockOutLocation FOREIGN KEY (ClockOutLocationId) REFERENCES CompanyLocations(Id),
    CONSTRAINT UQ_AttendanceLogs_EmployeeDate UNIQUE (EmployeeId, AttendanceDate)
);
GO

CREATE INDEX IX_AttendanceLogs_Date ON AttendanceLogs(AttendanceDate);
GO

-- Attendance Rejections Table
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='AttendanceRejections' AND xtype='U')
CREATE TABLE AttendanceRejections (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    EmployeeId UNIQUEIDENTIFIER NOT NULL,
    AttemptTime DATETIME2 NOT NULL,
    AttemptType NVARCHAR(20) NOT NULL,
    Latitude DECIMAL(10, 7) NULL,
    Longitude DECIMAL(10, 7) NULL,
    Accuracy FLOAT NULL,
    RejectionCode INT NOT NULL,
    RejectionMessage NVARCHAR(500) NOT NULL,
    MockLocationDetected BIT NOT NULL DEFAULT 0,
    EmulatorDetected BIT NOT NULL DEFAULT 0,
    RootDetected BIT NOT NULL DEFAULT 0,
    VpnDetected BIT NOT NULL DEFAULT 0,
    DeveloperOptionsEnabled BIT NOT NULL DEFAULT 0,
    UsbDebuggingEnabled BIT NOT NULL DEFAULT 0,
    DeviceId NVARCHAR(256) NULL,
    IpAddress NVARCHAR(50) NULL,
    DeviceInfo NVARCHAR(500) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    ModifiedAt DATETIME2 NULL,
    CONSTRAINT FK_AttendanceRejections_Employees FOREIGN KEY (EmployeeId) REFERENCES Employees(Id) ON DELETE CASCADE
);
GO

CREATE INDEX IX_AttendanceRejections_EmployeeTime ON AttendanceRejections(EmployeeId, AttemptTime);
GO

-- Security Alerts Table
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='SecurityAlerts' AND xtype='U')
CREATE TABLE SecurityAlerts (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    EmployeeId UNIQUEIDENTIFIER NOT NULL,
    AlertType INT NOT NULL,
    Severity INT NOT NULL,
    Message NVARCHAR(500) NOT NULL,
    Details NVARCHAR(MAX) NULL,
    Latitude DECIMAL(10, 7) NULL,
    Longitude DECIMAL(10, 7) NULL,
    DeviceId NVARCHAR(256) NULL,
    IpAddress NVARCHAR(50) NULL,
    IsResolved BIT NOT NULL DEFAULT 0,
    ResolvedAt DATETIME2 NULL,
    ResolvedBy NVARCHAR(200) NULL,
    Resolution NVARCHAR(500) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    ModifiedAt DATETIME2 NULL,
    CONSTRAINT FK_SecurityAlerts_Employees FOREIGN KEY (EmployeeId) REFERENCES Employees(Id) ON DELETE CASCADE
);
GO

CREATE INDEX IX_SecurityAlerts_Unresolved ON SecurityAlerts(IsResolved, Severity);
GO

-- Audit Logs Table
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='AuditLogs' AND xtype='U')
CREATE TABLE AuditLogs (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    EmployeeId UNIQUEIDENTIFIER NULL,
    EmployeeEmail NVARCHAR(200) NULL,
    Action INT NOT NULL,
    EntityType NVARCHAR(100) NOT NULL,
    EntityId NVARCHAR(100) NULL,
    OldValues NVARCHAR(MAX) NULL,
    NewValues NVARCHAR(MAX) NULL,
    IpAddress NVARCHAR(50) NULL,
    UserAgent NVARCHAR(500) NULL,
    AdditionalInfo NVARCHAR(MAX) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    ModifiedAt DATETIME2 NULL,
    CONSTRAINT FK_AuditLogs_Employees FOREIGN KEY (EmployeeId) REFERENCES Employees(Id) ON DELETE SET NULL
);
GO

CREATE INDEX IX_AuditLogs_CreatedAt ON AuditLogs(CreatedAt);
CREATE INDEX IX_AuditLogs_Entity ON AuditLogs(EntityType, EntityId);
GO

PRINT 'Schema created successfully!';
GO
