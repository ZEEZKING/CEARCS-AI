using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CEARCS.Application.Features.AI.DTOs;
using CEARCS.Application.Features.AI.Interfaces;
using CEARCS.Infrastructure.AI.Clients;
using CEARCS.Infrastructure.AI.Prompts;
using Microsoft.Extensions.Logging;

namespace CEARCS.Infrastructure.AI.Services;

public class OllamaAIService : IAIService
{
    private readonly OllamaClient _ollamaClient;
    private readonly EmergencyPromptBuilder _promptBuilder;
    private readonly ILogger<OllamaAIService> _logger;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true
    };

    public OllamaAIService(
        OllamaClient ollamaClient,
        EmergencyPromptBuilder promptBuilder,
        ILogger<OllamaAIService> logger)
    {
        _ollamaClient = ollamaClient;
        _promptBuilder = promptBuilder;
        _logger = logger;
    }

    public async Task<EmergencyAnalysisResult> AnalyzeEmergencyAsync(
        EmergencyAnalysisRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("[Stage 2/5] IAIService started. Orchestrating AI emergency dispatcher analysis. AlertType={AlertType}, Coordinates=({Lat:F6},{Lon:F6})",
            request.AlertType ?? "Unknown", request.Latitude, request.Longitude);

        var systemPrompt = _promptBuilder.BuildSystemPrompt();
        var userPrompt = _promptBuilder.BuildUserPrompt(request);

        _logger.LogInformation("[Stage 3/5] Prompt built. SystemPromptLength={SystemLen}, UserPromptLength={UserLen}",
            systemPrompt.Length, userPrompt.Length);

        var stopwatch = Stopwatch.StartNew();
        var response = await _ollamaClient.SendChatAsync(systemPrompt, userPrompt, cancellationToken);
        stopwatch.Stop();

        var promptLength = systemPrompt.Length + userPrompt.Length;
        const int expectedOutputFields = 11;
        _logger.LogInformation("Gemma Inference Metrics: PromptLength={PromptLength}, ExpectedOutputFields={ExpectedOutputFields}, InferenceDuration={InferenceDuration}ms",
            promptLength, expectedOutputFields, stopwatch.ElapsedMilliseconds);

        _logger.LogInformation("[DIAGNOSTIC] OllamaAIService received response from SendChatAsync. response is null: {RespNull}, response.Message is null: {MsgNull}, response.Message.Content is null or whitespace: {ContentNull}",
            response is null, response?.Message is null, string.IsNullOrWhiteSpace(response?.Message?.Content));

        if (response?.Message?.Content is null || string.IsNullOrWhiteSpace(response.Message.Content))
        {
            _logger.LogWarning("Ollama returned a null or empty response. Returning null to indicate AI analysis unavailable.");
            return null!;
        }

        var rawContent = response.Message.Content.Trim();
        _logger.LogInformation("[Stage 5/5] Ollama returned payload. Length={Length} characters. Parsing JSON and returning response...", rawContent.Length);

        _logger.LogInformation("[DIAGNOSTIC] Markdown fences exist check: StartsWith ```json: {StartsWithJson}, StartsWith ```: {StartsWithTicks}, EndsWith ```: {EndsWithTicks}",
            rawContent.StartsWith("```json", StringComparison.OrdinalIgnoreCase),
            rawContent.StartsWith("```", StringComparison.OrdinalIgnoreCase),
            rawContent.EndsWith("```", StringComparison.OrdinalIgnoreCase));

        // Strip markdown code fences if present despite system instructions
        if (rawContent.StartsWith("```json", StringComparison.OrdinalIgnoreCase))
        {
            rawContent = rawContent.Substring(7).Trim();
        }
        else if (rawContent.StartsWith("```", StringComparison.OrdinalIgnoreCase))
        {
            rawContent = rawContent.Substring(3).Trim();
        }
        if (rawContent.EndsWith("```", StringComparison.OrdinalIgnoreCase))
        {
            rawContent = rawContent.Substring(0, rawContent.Length - 3).Trim();
        }

        _logger.LogInformation("[DIAGNOSTIC] Raw content after markdown fence stripping: {StrippedContent}", rawContent);

        try
        {
            _logger.LogDebug("Attempting JSON deserialization of AI response payload.");
            var result = JsonSerializer.Deserialize<EmergencyAnalysisResult>(rawContent, _jsonOptions);

            _logger.LogInformation("[DIAGNOSTIC] JsonSerializer.Deserialize<EmergencyAnalysisResult> result is null? {ResultNull}", result is null);

            if (result is not null)
            {
                var sanitized = SanitizeResult(result, request);
                _logger.LogInformation("[Stage 5/5] Successfully parsed and validated AI dispatcher analysis. Returning response. Classification={Classification}, Severity={Severity}, Urgency={Urgency}, Confidence={Confidence:F2}",
                    sanitized.Classification, sanitized.Severity, sanitized.ResponseUrgency, sanitized.Confidence);
                return sanitized;
            }

            _logger.LogWarning("JSON deserialization resulted in a null object. Returning null to indicate AI analysis unavailable.");
            return null!;
        }
        catch (JsonException ex)
        {
            _logger.LogError("[DIAGNOSTIC] JsonException thrown during JsonSerializer.Deserialize<EmergencyAnalysisResult>. Full Exception: {ExceptionMessage}", ex.ToString());
            _logger.LogError(ex, "Failed to parse Ollama response as JSON. RawSnippet={Snippet}. Returning null to indicate AI analysis unavailable.",
                rawContent.Length > 200 ? rawContent.Substring(0, 200) + "..." : rawContent);
            return null!;
        }
    }

    private static EmergencyAnalysisResult SanitizeResult(EmergencyAnalysisResult result, EmergencyAnalysisRequest request)
    {
        var category = string.IsNullOrWhiteSpace(request.AlertType) ? "Other" : request.AlertType.Trim();

        // TASK 2: Populate Classification and SuggestedCategory directly from application context (request.AlertType)
        var classification = category;
        var severity = string.IsNullOrWhiteSpace(result.Severity) ? "High" : result.Severity.Trim();
        var confidence = result.Confidence <= 0 || result.Confidence > 1.0 ? 0.75 : result.Confidence;
        var priority = string.IsNullOrWhiteSpace(result.Priority) ? "P2" : result.Priority.Trim();

        var hazards = CleanStringList(result.Hazards, new[] { "Unverified situational hazard — assess scene with caution" });
        var firstAidSteps = CleanStringList(result.FirstAidSteps, new[] { "Ensure immediate personal safety and follow emergency dispatcher instructions" });
        var recommendedUnits = CleanStringList(result.RecommendedUnits, new[] { "Campus Security" });

        var incidentSummary = string.IsNullOrWhiteSpace(result.IncidentSummary)
            ? $"Reported {category} emergency at coordinates ({request.Latitude:F4}, {request.Longitude:F4}). Immediate triage assessment initiated."
            : result.IncidentSummary.Trim();

        var dispatcherBrief = string.IsNullOrWhiteSpace(result.DispatcherBrief)
            ? $"Arriving units should approach with caution and verify condition of reported {category} incident."
            : result.DispatcherBrief.Trim();

        // TASK 2: Populate SuggestedCategory directly from application context
        var suggestedCategory = category;

        var likelyCauses = CleanStringList(result.LikelyCauses, Array.Empty<string>());
        var escalationRisks = CleanStringList(result.EscalationRisks, Array.Empty<string>());
        var responderPrecautions = CleanStringList(result.ResponderPrecautions, Array.Empty<string>());

        var responseUrgency = string.IsNullOrWhiteSpace(result.ResponseUrgency) ? "Immediate" : result.ResponseUrgency.Trim();

        return new EmergencyAnalysisResult(
            Classification: classification,
            Severity: severity,
            Confidence: confidence,
            Priority: priority,
            Hazards: hazards,
            FirstAidSteps: firstAidSteps,
            IncidentSummary: incidentSummary,
            DispatcherBrief: dispatcherBrief,
            RecommendedUnits: recommendedUnits,
            RequiresImmediateEvacuation: result.RequiresImmediateEvacuation,
            SuggestedCategory: suggestedCategory,
            LikelyCauses: likelyCauses,
            EscalationRisks: escalationRisks,
            ResponderPrecautions: responderPrecautions,
            ResponseUrgency: responseUrgency
        );
    }

    private static IReadOnlyList<string> CleanStringList(IEnumerable<string>? input, string[] fallback)
    {
        if (input is null)
            return fallback;

        var cleaned = input
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return cleaned.Count > 0 ? cleaned : fallback;
    }

    private static EmergencyAnalysisResult GetFallbackResult(EmergencyAnalysisRequest request)
    {
        var category = string.IsNullOrWhiteSpace(request.AlertType) ? "Other" : request.AlertType;

        return new EmergencyAnalysisResult(
            Classification: category,
            Severity: "High",
            Confidence: 0.5,
            Priority: "P2",
            Hazards: new[] { "Unverified situational condition" },
            FirstAidSteps: new[] { "Ensure personal safety and await arriving professional responders." },
            IncidentSummary: "Automated triage analysis currently unavailable. Manual assessment required based on initial emergency report.",
            DispatcherBrief: $"Immediate dispatch recommended for reported {category} emergency. First responders should conduct immediate scene evaluation.",
            RecommendedUnits: new[] { "Campus Security" },
            RequiresImmediateEvacuation: false,
            SuggestedCategory: category,
            LikelyCauses: new[] { "Unverified initial report" },
            EscalationRisks: new[] { "Unknown situation evolution" },
            ResponderPrecautions: new[] { "Exercise standard situational awareness and tactical safety protocols" },
            ResponseUrgency: "Immediate"
        );
    }
}
