using CEARCS.Application.Settings;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace CEARCS.Web.HealthChecks;

public class TelegramHealthCheck : IHealthCheck
{
    private readonly TelegramSettings _settings;

    public TelegramHealthCheck(IOptions<TelegramSettings> options)
    {
        _settings = options.Value;
    }

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_settings.BotToken) ||
            _settings.BotToken.StartsWith("REPLACE"))
        {
            return Task.FromResult(HealthCheckResult.Degraded(
                "Telegram BotToken is not configured."));
        }

        // Token format: digits:alphanumeric (e.g. 123456789:ABCDefgh...)
        var parts = _settings.BotToken.Split(':');
        if (parts.Length != 2 || !long.TryParse(parts[0], out _))
        {
            return Task.FromResult(HealthCheckResult.Unhealthy(
                "Telegram BotToken format is invalid."));
        }

        return Task.FromResult(HealthCheckResult.Healthy("Telegram BotToken is configured."));
    }
}
