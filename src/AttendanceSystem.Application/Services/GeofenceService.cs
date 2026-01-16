using AttendanceSystem.Application.Interfaces.Repositories;
using AttendanceSystem.Application.Interfaces.Services;
using AttendanceSystem.Domain.Entities;

namespace AttendanceSystem.Application.Services;

/// <summary>
/// Geofence validation service using Haversine formula
/// </summary>
public class GeofenceService : IGeofenceService
{
    private readonly IUnitOfWork _unitOfWork;
    private const double EarthRadiusMeters = 6371000;

    public GeofenceService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<GeofenceValidationResult> ValidateLocationAsync(Guid employeeId, double latitude, double longitude, double accuracy)
    {
        var locations = await _unitOfWork.CompanyLocations.GetEmployeeLocationsAsync(employeeId);
        
        if (!locations.Any())
        {
            return new GeofenceValidationResult
            {
                IsWithinGeofence = false,
                RejectionReason = "No locations assigned to employee. Contact HR."
            };
        }

        CompanyLocation? nearestLocation = null;
        double nearestDistance = double.MaxValue;

        foreach (var location in locations)
        {
            var distance = CalculateDistance(
                latitude, longitude,
                (double)location.Latitude, (double)location.Longitude);

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestLocation = location;
            }

            // Check if within geofence (radius + accuracy buffer)
            var effectiveRadius = location.RadiusMeters + accuracy;
            if (distance <= effectiveRadius)
            {
                return new GeofenceValidationResult
                {
                    IsWithinGeofence = true,
                    MatchedLocation = location,
                    Distance = distance
                };
            }
        }

        return new GeofenceValidationResult
        {
            IsWithinGeofence = false,
            MatchedLocation = null,
            Distance = nearestDistance,
            RejectionReason = $"You are {nearestDistance:F0} meters from the nearest allowed location ({nearestLocation?.Name}). Please move within {nearestLocation?.RadiusMeters}m to clock in."
        };
    }

    /// <summary>
    /// Calculate distance between two points using Haversine formula
    /// </summary>
    public double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
    {
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        return EarthRadiusMeters * c;
    }

    private static double ToRadians(double degrees)
    {
        return degrees * Math.PI / 180;
    }
}
