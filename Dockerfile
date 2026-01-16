# Attendance System API Dockerfile
# Multi-stage build for .NET 8.0

# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution and project files
COPY ["AttendanceSystem.sln", "."]
COPY ["src/AttendanceSystem.Domain/AttendanceSystem.Domain.csproj", "src/AttendanceSystem.Domain/"]
COPY ["src/AttendanceSystem.Application/AttendanceSystem.Application.csproj", "src/AttendanceSystem.Application/"]
COPY ["src/AttendanceSystem.Infrastructure/AttendanceSystem.Infrastructure.csproj", "src/AttendanceSystem.Infrastructure/"]
COPY ["src/AttendanceSystem.API/AttendanceSystem.API.csproj", "src/AttendanceSystem.API/"]

# Restore dependencies
RUN dotnet restore

# Copy the rest of the source code
COPY . .

# Build the application
WORKDIR "/src/src/AttendanceSystem.API"
RUN dotnet build -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Create non-root user for security
RUN addgroup --system --gid 1000 appgroup && \
    adduser --system --uid 1000 --ingroup appgroup appuser

# Copy published files
COPY --from=publish /app/publish .

# Create logs directory
RUN mkdir -p /app/logs && chown -R appuser:appgroup /app/logs

# Set environment variables
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
ENV DOTNET_RUNNING_IN_CONTAINER=true

# Switch to non-root user
USER appuser

# Expose port
EXPOSE 8080

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:8080/health/live || exit 1

# Entry point
ENTRYPOINT ["dotnet", "AttendanceSystem.API.dll"]
