using CEARCS.Application.Interfaces;
using CEARCS.Domain.Entities;
using CEARCS.Domain.Enums;

namespace CEARCS.Application.Services;


public class AlertClusteringService(
    IRepository<EmergencyAlert> alertRepository,
    IRepository<AlertReporter> reporterRepository)
{
    private const double ClusterRadiusMeters = 50.0;
    private const int ClusterTimeWindowMinutes = 5;

    private readonly IRepository<EmergencyAlert> _alertRepository = alertRepository;
    private readonly IRepository<AlertReporter> _reporterRepository = reporterRepository;

    
    public async Task<EmergencyAlert?> TryClusterAsync(
        Guid studentId,
        AlertType alertType,
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow.AddMinutes(-ClusterTimeWindowMinutes);

        // Get recent pending/acknowledged alerts of the same type within the time window
        var candidates = await _alertRepository.GetAllBySpecAsync(
            a => a.AlertType == alertType
              && (a.AlertStatus == AlertStatus.Pending || a.AlertStatus == AlertStatus.Acknowledged)
              && a.CreatedAt >= cutoff,
            cancellationToken);

        foreach (var candidate in candidates)
        {
            double distance = HaversineDistanceMeters(
                candidate.Latitude, candidate.Longitude,
                latitude, longitude);

            if (distance <= ClusterRadiusMeters)
            {
                // Check if this student already reported this alert
                bool alreadyReported = await _reporterRepository.ExistsAsync(
                    r => r.EmergencyAlertId == candidate.Id && r.StudentId == studentId,
                    cancellationToken);

                if (alreadyReported)
                    return candidate; // Silently deduplicate

                // Add reporter and increase confidence
                var reporter = new AlertReporter
                {
                    EmergencyAlertId = candidate.Id,
                    StudentId = studentId,
                    ReportedAt = DateTime.UtcNow
                };

                await _reporterRepository.AddAsync(reporter, cancellationToken);

                // Increase confidence: each additional report adds 0.2, capped at 5.0
                candidate.ConfidenceScore = Math.Min(candidate.ConfidenceScore + 0.2, 5.0);
                candidate.LastReportedAt = DateTime.UtcNow;
                candidate.UpdatedAt = DateTime.UtcNow;

                await _alertRepository.UpdateAsync(candidate, cancellationToken);

                return candidate;
            }
        }

        return null; // No cluster found — create a new alert
    }

    
    public static double HaversineDistanceMeters(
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
