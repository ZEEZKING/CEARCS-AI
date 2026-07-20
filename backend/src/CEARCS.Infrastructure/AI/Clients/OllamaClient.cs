using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CEARCS.Application.Settings;
using CEARCS.Infrastructure.AI.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CEARCS.Infrastructure.AI.Clients;

public class OllamaClient
{
    private readonly HttpClient _httpClient;
    private readonly OllamaSettings _settings;
    private readonly ILogger<OllamaClient> _logger;

    public OllamaClient(
        HttpClient httpClient,
        IOptions<OllamaSettings> settings,
        ILogger<OllamaClient> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<OllamaChatResponse?> SendChatAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var requestId = Guid.NewGuid();

        _logger.LogInformation("[Stage 4/5] Calling Ollama HTTP POST {BaseUrl}/api/chat. RequestId={RequestId}, Model={Model}, TimeoutSeconds={TimeoutSeconds}",
            _settings.BaseUrl, requestId, _settings.Model, _settings.RequestTimeoutSeconds);

        try
        {
            var messages = new List<OllamaChatMessage>
            {
                new("system", systemPrompt),
                new("user", userPrompt)
            };

            var options = new OllamaChatOptions(
                Temperature: _settings.Temperature,
                TopP: _settings.TopP,
                TopK: _settings.TopK,
                NumPredict: _settings.MaxTokens,
                NumCtx: _settings.ContextWindow,
                RepeatPenalty: _settings.RepeatPenalty,
                Stop: _settings.Stop
            );

            var request = new OllamaChatRequest(
                Model: _settings.Model,
                Messages: messages,
                Options: options,
                Stream: false,
                Format: "json",
                Think: false
            );

            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(_settings.RequestTimeoutSeconds));
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

            var requestJson = JsonSerializer.Serialize(request, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
            _logger.LogInformation("[DIAGNOSTIC] Sending Request JSON to Ollama: {RequestJson}. Stream={Stream}", requestJson, request.Stream);

            var response = await _httpClient.PostAsJsonAsync(
                "/api/chat",
                request,
                new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase },
                linkedCts.Token);

            stopwatch.Stop();

            var rawBody = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogInformation("========== RAW OLLAMA RESPONSE ==========\n{RawBody}\n=========================================", rawBody);
            _logger.LogInformation("[DIAGNOSTIC] Response Length: {Length}, First 500 chars: {First500}, Last 500 chars: {Last500}",
                rawBody.Length,
                rawBody.Length > 500 ? rawBody.Substring(0, 500) : rawBody,
                rawBody.Length > 500 ? rawBody.Substring(rawBody.Length - 500) : rawBody);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("[Stage 4/5] Ollama chat execution failed. RequestId={RequestId}, StatusCode={StatusCode}, DurationMs={DurationMs}, Error={Error}",
                    requestId, (int)response.StatusCode, stopwatch.ElapsedMilliseconds, rawBody);
                return null;
            }

            var chatResponse = JsonSerializer.Deserialize<OllamaChatResponse>(
                rawBody,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            _logger.LogInformation("[DIAGNOSTIC] Deserialized OllamaChatResponse: {ChatResponse}", chatResponse);
            _logger.LogInformation("[DIAGNOSTIC] Property Existence Check -> ResponseExists: {Resp}, MessageExists: {Msg}, MessageContentExists: {MsgContent}, RawContainsContent: {RawContent}",
                chatResponse is not null, chatResponse?.Message is not null, chatResponse?.Message?.Content is not null, rawBody.Contains("\"content\"", StringComparison.OrdinalIgnoreCase));
            _logger.LogInformation("[DIAGNOSTIC] Null Check -> chatResponse is null? {RespNull}, chatResponse.Message is null? {MsgNull}, chatResponse.Message.Content is null or whitespace? {ContentNull}",
                chatResponse is null, chatResponse?.Message is null, string.IsNullOrWhiteSpace(chatResponse?.Message?.Content));

            _logger.LogInformation("[Stage 4/5] Ollama returned response. RequestId={RequestId}, DurationMs={DurationMs}, Done={Done}",
                requestId, stopwatch.ElapsedMilliseconds, chatResponse?.Done ?? false);

            return chatResponse;
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Ollama chat execution timed out after {TimeoutSeconds}s. RequestId={RequestId}, DurationMs={DurationMs}",
                _settings.RequestTimeoutSeconds, requestId, stopwatch.ElapsedMilliseconds);
            return null;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Ollama chat execution encountered an exception. RequestId={RequestId}, DurationMs={DurationMs}",
                requestId, stopwatch.ElapsedMilliseconds);
            return null;
        }
    }
}
