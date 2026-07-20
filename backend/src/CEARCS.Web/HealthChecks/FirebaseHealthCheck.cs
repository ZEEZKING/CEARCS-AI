using CEARCS.Application.Settings;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace CEARCS.Web.HealthChecks;

public class FirebaseHealthCheck : IHealthCheck
{
    private readonly FirebaseSettings _settings;

    public FirebaseHealthCheck(IOptions<FirebaseSettings> options)
    {
        _settings = options.Value;
    }

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_settings.CredentialsPath) ||
            _settings.CredentialsPath.StartsWith("REPLACE"))
        {
            return Task.FromResult(HealthCheckResult.Degraded(
                "Firebase CredentialsPath is not configured."));
        }

        var path = Path.IsPathRooted(_settings.CredentialsPath)
            ? _settings.CredentialsPath
            : Path.Combine(AppContext.BaseDirectory, _settings.CredentialsPath);

        if (!File.Exists(path))
        {
            return Task.FromResult(HealthCheckResult.Unhealthy(
                $"Firebase service account file not found at: {path}"));
        }

        var isInitialized = FirebaseAdmin.FirebaseApp.DefaultInstance is not null;
        return Task.FromResult(isInitialized
            ? HealthCheckResult.Healthy("Firebase initialized.")
            : HealthCheckResult.Degraded("Firebase not yet initialized."));
    }
}
