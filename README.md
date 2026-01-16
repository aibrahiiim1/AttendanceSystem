# Attendance System API

A secure mobile attendance system with GPS geofencing and biometric authentication support.

## 🏗️ Architecture

This solution follows Clean Architecture principles with the following layers:

```
AttendanceSystem.API/
├── src/
│   ├── AttendanceSystem.Domain/        # Entities, Enums, Common classes
│   ├── AttendanceSystem.Application/   # DTOs, Interfaces, Services
│   ├── AttendanceSystem.Infrastructure/# DbContext, Repositories, EF Core
│   └── AttendanceSystem.API/           # Controllers, Middleware, Config
├── tests/
│   └── AttendanceSystem.Tests/         # Unit & Integration tests
├── database/
│   ├── 01-Schema.sql                   # Database schema
│   └── 02-SeedData.sql                 # Test data
└── AttendanceSystem.sln                # Solution file
```

## 🚀 Getting Started

### Prerequisites

- .NET 8.0 SDK
- SQL Server 2019+ (or SQL Server Express/LocalDB)
- Visual Studio 2022 / VS Code / Rider

### Setup

1. **Clone the repository**
   ```bash
   git clone <repository-url>
   cd AttendanceSystem.API
   ```

2. **Restore packages**
   ```bash
   dotnet restore
   ```

3. **Update connection string**
   
   Edit `src/AttendanceSystem.API/appsettings.Development.json`:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Server=localhost;Database=AttendanceSystem_Dev;Trusted_Connection=True;TrustServerCertificate=True"
     }
   }
   ```

4. **Create and seed the database**
   
   **Option A: Automatic (Recommended)**
   
   Simply run the API in Development mode - it will automatically:
   - Apply migrations
   - Seed test data with properly hashed passwords
   
   ```bash
   cd src/AttendanceSystem.API
   dotnet run --environment Development
   ```

   **Option B: Manual with EF Core migrations**
   ```bash
   cd src/AttendanceSystem.API
   dotnet ef database update
   # Then run the API to seed data
   dotnet run
   ```
   
   **Note:** The SQL scripts in `/database/` are for reference only.
   Use the automatic seeding for correct password hashes.

5. **Run the API**
   ```bash
   cd src/AttendanceSystem.API
   dotnet run
   ```

6. **Access Swagger UI**
   
   Open: https://localhost:5001/swagger

## 🔐 Authentication

The API uses JWT Bearer authentication.

### Test Accounts

| Email | Password | Role |
|-------|----------|------|
| admin@techcorp.com | Password123! | Admin |
| hr@techcorp.com | Password123! | HR |
| manager@techcorp.com | Password123! | Manager |
| test@techcorp.com | Password123! | Employee |

### Login Flow

```http
POST /api/auth/login
Content-Type: application/json

{
  "email": "test@techcorp.com",
  "password": "Password123!",
  "deviceId": "your-device-id",
  "deviceInfo": {
    "platform": "Android",
    "model": "Pixel 6",
    "osVersion": "14",
    "appVersion": "1.0.0"
  }
}
```

## 📍 API Endpoints

### Authentication
- `POST /api/auth/login` - Login and get tokens
- `POST /api/auth/refresh` - Refresh access token
- `POST /api/auth/logout` - Logout and revoke tokens

### Attendance
- `POST /api/attendance/clock-in` - Record clock in
- `POST /api/attendance/clock-out` - Record clock out
- `GET /api/attendance/status` - Get today's status
- `GET /api/attendance/history` - Get attendance history
- `GET /api/attendance/locations` - Get assigned locations

### Admin (Requires Admin/HR role)
- `GET /api/admin/dashboard` - Dashboard summary
- `GET /api/admin/employees` - List employees
- `GET /api/admin/employees/{id}` - Employee details
- `POST /api/admin/employees/{id}/unbind-device` - Unbind device
- `POST /api/admin/employees/{id}/unlock` - Unlock account
- `GET /api/admin/attendance` - Attendance list
- `GET /api/admin/security-alerts` - Security alerts
- `POST /api/admin/security-alerts/{id}/resolve` - Resolve alert
- `GET /api/admin/rejections` - Rejection history

### Health
- `GET /health` - Full health check
- `GET /health/ready` - Readiness check (DB)
- `GET /health/live` - Liveness check
- `GET /api/health/ping` - Simple ping
- `GET /api/health/info` - API info

## 🛡️ Security Features

- **JWT Authentication** - Secure token-based auth
- **Device Binding** - One device per employee
- **Geofencing** - GPS-based location validation
- **Security Checks** - Mock location, emulator, root detection
- **Rate Limiting** - Prevent brute force attacks
- **Audit Logging** - Complete audit trail

## 📁 Project Structure

### Domain Layer
- Entities (Company, Employee, AttendanceLog, etc.)
- Enums (AttendanceStatus, RejectionCode, etc.)
- Common base classes

### Application Layer
- DTOs for API communication
- Service interfaces
- Service implementations
- Repository interfaces

### Infrastructure Layer
- Entity Framework Core DbContext
- Repository implementations
- Unit of Work
- Token Service

### API Layer
- Controllers
- Middleware (Exception, Logging)
- Configuration

## 🧪 Testing

```bash
# Run all tests
dotnet test

# Run with coverage
dotnet test --collect:"XPlat Code Coverage"
```

## 🔧 Configuration

### appsettings.json

```json
{
  "Jwt": {
    "SecretKey": "your-secret-key-min-32-chars",
    "Issuer": "AttendanceSystem",
    "Audience": "AttendanceApp",
    "AccessTokenExpirationMinutes": 60,
    "RefreshTokenExpirationDays": 7
  },
  "Security": {
    "MaxLoginAttempts": 5,
    "LockoutDurationMinutes": 30,
    "AllowEmulators": false,
    "AllowRootedDevices": false,
    "AllowVpn": false
  },
  "Geofencing": {
    "DefaultRadiusMeters": 100,
    "MinAccuracyMeters": 50
  }
}
```

## 📦 Deployment

### Docker (Coming Soon)

```bash
docker build -t attendance-api .
docker run -p 5000:80 attendance-api
```

### Azure App Service

1. Create App Service in Azure Portal
2. Configure connection string in Application Settings
3. Deploy from Visual Studio or CI/CD pipeline

### IIS

1. Publish the application
2. Create IIS site pointing to publish folder
3. Install .NET 8.0 Hosting Bundle

## 📄 License

This project is proprietary software.

## 📞 Support

For support, contact: support@attendancesystem.com
