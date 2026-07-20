using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using CEARCS.Application.Settings;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CEARCS.Web.HealthChecks;

public class OllamaHealthCheck : IHealthCheck
{
    private readonly HttpClient _httpClient;
    private readonly OllamaSettings _settings;
    private readonly ILogger<OllamaHealthCheck> _logger;

    public OllamaHealthCheck(
        HttpClient httpClient,
        IOptions<OllamaSettings> settings,
        ILogger<OllamaHealthCheck> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var baseUri = new Uri(_settings.BaseUrl);
            var tagsUri = new Uri(baseUri, "/api/tags");

            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

            var response = await _httpClient.GetAsync(tagsUri, linkedCts.Token);

            if (response.IsSuccessStatusCode)
            {
                return HealthCheckResult.Healthy($"Ollama is reachable at {_settings.BaseUrl} (Model configured: {_settings.Model}).");
            }

            return HealthCheckResult.Degraded($"Ollama returned status code {(int)response.StatusCode} at {_settings.BaseUrl}.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Ollama health check failed against {BaseUrl}.", _settings.BaseUrl);
            return HealthCheckResult.Unhealthy($"Ollama is unreachable at {_settings.BaseUrl}: {ex.Message}");
        }
    }
}
