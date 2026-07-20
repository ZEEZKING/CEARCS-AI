using CEARCS.Application.Settings;
using Microsoft.Extensions.Options;

namespace CEARCS.Application.Services;

public class CampusBoundaryService : ICampusBoundaryService
{
    private readonly CampusBoundarySettings _settings;

    public CampusBoundaryService(IOptions<CampusBoundarySettings> options)
    {
        _settings = options.Value;

        if (_settings.RadiusMeters <= 0)
            throw new InvalidOperationException("CampusBoundary:RadiusMeters must be greater than zero.");
    }

    public bool IsWithinCampus(double latitude, double longitude)
    {
        double distance = HaversineDistanceMeters(
            _settings.CenterLatitude,
            _settings.CenterLongitude,
            latitude,
            longitude);

        return distance <= _settings.RadiusMeters;
    }

    private static double HaversineDistanceMeters(
        double lat1, double lon1,
        double lat2, double lon2)
    {
        const double EarthRadiusMeters = 6_371_000;

        double dLat = ToRadians(lat2 - lat1);
        double dLon = ToRadians(lon2 - lon1);

        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                 + Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2))
                 * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        return EarthRadiusMeters * c;
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180.0;
}
