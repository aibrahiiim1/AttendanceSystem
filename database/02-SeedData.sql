-- =============================================
-- Attendance System Seed Data
-- Test/Development Data
-- =============================================
-- 
-- IMPORTANT: DO NOT USE THIS SQL SCRIPT FOR SEEDING!
-- 
-- The password hashes in this script are placeholders and will NOT work.
-- 
-- Instead, use one of these methods:
-- 
-- 1. RECOMMENDED: Run the API in Development mode
--    The DatabaseSeeder will automatically create test users with
--    properly hashed passwords.
--    
--    dotnet run --project src/AttendanceSystem.API --environment Development
--
-- 2. Use Entity Framework migrations:
--    dotnet ef database update
--
-- Test Credentials (created by DatabaseSeeder):
--   admin@techcorp.com / Password123! (Admin)
--   hr@techcorp.com / Password123! (HR)  
--   manager@techcorp.com / Password123! (Manager)
--   test@techcorp.com / Password123! (Employee)
--
-- =============================================

-- IMPORTANT: Run 01-Schema.sql first!

-- =============================================
-- SEED DATA
-- =============================================

-- Clear existing data (for re-seeding)
DELETE FROM AuditLogs;
DELETE FROM SecurityAlerts;
DELETE FROM AttendanceRejections;
DELETE FROM AttendanceLogs;
DELETE FROM RefreshTokens;
DELETE FROM DeviceBindings;
DELETE FROM EmployeeShifts;
DELETE FROM EmployeeLocations;
DELETE FROM Shifts;
DELETE FROM CompanyLocations;
DELETE FROM Employees;
DELETE FROM Departments;
DELETE FROM Companies;
GO

-- Insert Company
DECLARE @CompanyId UNIQUEIDENTIFIER = NEWID();
INSERT INTO Companies (Id, Name, Code, Address, Phone, Email, IsActive)
VALUES (@CompanyId, 'TechCorp International', 'TECHCORP', '123 Business Park, Cairo, Egypt', '+20-2-1234567', 'info@techcorp.com', 1);

-- Insert Departments
DECLARE @ITDeptId UNIQUEIDENTIFIER = NEWID();
DECLARE @HRDeptId UNIQUEIDENTIFIER = NEWID();
DECLARE @SalesDeptId UNIQUEIDENTIFIER = NEWID();
DECLARE @AdminDeptId UNIQUEIDENTIFIER = NEWID();

INSERT INTO Departments (Id, CompanyId, Name, Code, Description, IsActive) VALUES
(@ITDeptId, @CompanyId, 'Information Technology', 'IT', 'IT Department', 1),
(@HRDeptId, @CompanyId, 'Human Resources', 'HR', 'HR Department', 1),
(@SalesDeptId, @CompanyId, 'Sales', 'SALES', 'Sales Department', 1),
(@AdminDeptId, @CompanyId, 'Administration', 'ADMIN', 'Administration Department', 1);

-- Insert Locations (Cairo Office)
-- Using coordinates for Cairo, Egypt area
DECLARE @MainOfficeId UNIQUEIDENTIFIER = NEWID();
DECLARE @BranchOfficeId UNIQUEIDENTIFIER = NEWID();

INSERT INTO CompanyLocations (Id, CompanyId, Name, Address, Latitude, Longitude, RadiusMeters, IsActive) VALUES
(@MainOfficeId, @CompanyId, 'Main Office - Cairo', '123 Business Park, New Cairo', 30.0444196, 31.2357116, 100, 1),
(@BranchOfficeId, @CompanyId, 'Branch Office - Giza', '456 Pyramids Road, Giza', 30.0131274, 31.2088569, 100, 1);

-- Insert Shifts
DECLARE @MorningShiftId UNIQUEIDENTIFIER = NEWID();
DECLARE @EveningShiftId UNIQUEIDENTIFIER = NEWID();

INSERT INTO Shifts (Id, CompanyId, Name, StartTime, EndTime, GraceMinutes, IsActive) VALUES
(@MorningShiftId, @CompanyId, 'Morning Shift', '09:00:00', '17:00:00', 15, 1),
(@EveningShiftId, @CompanyId, 'Evening Shift', '14:00:00', '22:00:00', 15, 1);

-- =============================================
-- INSERT EMPLOYEES
-- Password for all test users: "Password123!"
-- Generated using HMACSHA512
-- =============================================

-- The password hash below is generated using the following C# code:
-- using var hmac = new HMACSHA512();
-- var salt = hmac.Key;
-- var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes("Password123!"));

-- For simplicity in seeding, we'll use a fixed salt
-- NOTE: In production, each user should have a unique salt generated at registration

DECLARE @TestSalt VARBINARY(MAX) = 0x8B7E8D9A0B1C2D3E4F5061728394A5B6C7D8E9F0A1B2C3D4E5F60718293A4B5C6D7E8F90A1B2C3D4E5F607182939A0B1C2D3E4F5061728394A5B6C7D8E9F0A1B2C3D4E5F607182939A0B1C2D3E4F5061728394A5B6C7D8E9F0A1B2C3D4E5F6071829;
DECLARE @TestHash VARBINARY(MAX) = 0x5A8D4E2F1B9C7A6E3D8F0B4C2A1E9D7F6B3A8C5E2D4F1A9B7C6E3D0F8A4B2C1E9D7F5A3B8C6E2D4F0A9B7C1E3D5F8A4B2C6E9D7F0A3B8C5E2D4F1A9B7C6E3D0F;

-- Admin User
DECLARE @AdminId UNIQUEIDENTIFIER = NEWID();
INSERT INTO Employees (Id, CompanyId, DepartmentId, EmployeeCode, FirstName, LastName, Email, Phone, PasswordHash, PasswordSalt, Role, IsActive)
VALUES (@AdminId, @CompanyId, @AdminDeptId, 'EMP001', 'Ahmed', 'Admin', 'admin@techcorp.com', '+20-100-0000001', @TestHash, @TestSalt, 4, 1);

-- HR User
DECLARE @HRUserId UNIQUEIDENTIFIER = NEWID();
INSERT INTO Employees (Id, CompanyId, DepartmentId, EmployeeCode, FirstName, LastName, Email, Phone, PasswordHash, PasswordSalt, Role, IsActive)
VALUES (@HRUserId, @CompanyId, @HRDeptId, 'EMP002', 'Sara', 'Hassan', 'hr@techcorp.com', '+20-100-0000002', @TestHash, @TestSalt, 3, 1);

-- Manager User
DECLARE @ManagerId UNIQUEIDENTIFIER = NEWID();
INSERT INTO Employees (Id, CompanyId, DepartmentId, EmployeeCode, FirstName, LastName, Email, Phone, PasswordHash, PasswordSalt, Role, IsActive)
VALUES (@ManagerId, @CompanyId, @ITDeptId, 'EMP003', 'Mohamed', 'Ali', 'manager@techcorp.com', '+20-100-0000003', @TestHash, @TestSalt, 2, 1);

-- Regular Employees
DECLARE @Emp1Id UNIQUEIDENTIFIER = NEWID();
DECLARE @Emp2Id UNIQUEIDENTIFIER = NEWID();
DECLARE @Emp3Id UNIQUEIDENTIFIER = NEWID();
DECLARE @Emp4Id UNIQUEIDENTIFIER = NEWID();
DECLARE @Emp5Id UNIQUEIDENTIFIER = NEWID();

INSERT INTO Employees (Id, CompanyId, DepartmentId, EmployeeCode, FirstName, LastName, Email, Phone, PasswordHash, PasswordSalt, Role, IsActive) VALUES
(@Emp1Id, @CompanyId, @ITDeptId, 'EMP004', 'Omar', 'Ibrahim', 'omar@techcorp.com', '+20-100-0000004', @TestHash, @TestSalt, 1, 1),
(@Emp2Id, @CompanyId, @ITDeptId, 'EMP005', 'Fatma', 'Ahmed', 'fatma@techcorp.com', '+20-100-0000005', @TestHash, @TestSalt, 1, 1),
(@Emp3Id, @CompanyId, @SalesDeptId, 'EMP006', 'Khaled', 'Mahmoud', 'khaled@techcorp.com', '+20-100-0000006', @TestHash, @TestSalt, 1, 1),
(@Emp4Id, @CompanyId, @SalesDeptId, 'EMP007', 'Nour', 'Youssef', 'nour@techcorp.com', '+20-100-0000007', @TestHash, @TestSalt, 1, 1),
(@Emp5Id, @CompanyId, @HRDeptId, 'EMP008', 'Hana', 'Saleh', 'hana@techcorp.com', '+20-100-0000008', @TestHash, @TestSalt, 1, 1);

-- Test user (for testing)
DECLARE @TestUserId UNIQUEIDENTIFIER = NEWID();
INSERT INTO Employees (Id, CompanyId, DepartmentId, EmployeeCode, FirstName, LastName, Email, Phone, PasswordHash, PasswordSalt, Role, IsActive)
VALUES (@TestUserId, @CompanyId, @ITDeptId, 'TEST001', 'Test', 'User', 'test@techcorp.com', '+20-100-9999999', @TestHash, @TestSalt, 1, 1);

-- Update Department Manager
UPDATE Departments SET ManagerId = @ManagerId WHERE Id = @ITDeptId;

-- Assign Employees to Locations
INSERT INTO EmployeeLocations (EmployeeId, LocationId, IsActive) VALUES
(@AdminId, @MainOfficeId, 1),
(@HRUserId, @MainOfficeId, 1),
(@ManagerId, @MainOfficeId, 1),
(@ManagerId, @BranchOfficeId, 1), -- Manager can clock in from both locations
(@Emp1Id, @MainOfficeId, 1),
(@Emp2Id, @MainOfficeId, 1),
(@Emp3Id, @BranchOfficeId, 1),
(@Emp4Id, @BranchOfficeId, 1),
(@Emp5Id, @MainOfficeId, 1),
(@TestUserId, @MainOfficeId, 1),
(@TestUserId, @BranchOfficeId, 1); -- Test user can use both

-- Assign Employees to Shifts
INSERT INTO EmployeeShifts (EmployeeId, ShiftId, EffectiveFrom, IsActive) VALUES
(@AdminId, @MorningShiftId, '2024-01-01', 1),
(@HRUserId, @MorningShiftId, '2024-01-01', 1),
(@ManagerId, @MorningShiftId, '2024-01-01', 1),
(@Emp1Id, @MorningShiftId, '2024-01-01', 1),
(@Emp2Id, @MorningShiftId, '2024-01-01', 1),
(@Emp3Id, @EveningShiftId, '2024-01-01', 1),
(@Emp4Id, @EveningShiftId, '2024-01-01', 1),
(@Emp5Id, @MorningShiftId, '2024-01-01', 1),
(@TestUserId, @MorningShiftId, '2024-01-01', 1);

-- =============================================
-- TEST ACCOUNTS SUMMARY
-- =============================================
-- | Email                 | Password      | Role     |
-- |-----------------------|---------------|----------|
-- | admin@techcorp.com    | Password123!  | Admin    |
-- | hr@techcorp.com       | Password123!  | HR       |
-- | manager@techcorp.com  | Password123!  | Manager  |
-- | omar@techcorp.com     | Password123!  | Employee |
-- | fatma@techcorp.com    | Password123!  | Employee |
-- | khaled@techcorp.com   | Password123!  | Employee |
-- | nour@techcorp.com     | Password123!  | Employee |
-- | hana@techcorp.com     | Password123!  | Employee |
-- | test@techcorp.com     | Password123!  | Employee |
-- =============================================

PRINT 'Seed data inserted successfully!';
PRINT '';
PRINT 'Test Accounts:';
PRINT '- admin@techcorp.com (Admin)';
PRINT '- hr@techcorp.com (HR)';
PRINT '- manager@techcorp.com (Manager)';
PRINT '- test@techcorp.com (Employee)';
PRINT '';
PRINT 'Password for all accounts: Password123!';
PRINT '';
PRINT 'NOTE: The password hash in this script is a placeholder.';
PRINT 'You need to generate proper hashes using the application or update manually.';
GO
