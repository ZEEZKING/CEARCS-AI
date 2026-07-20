using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CEARCS.Infrastructure.AI.Models;

public record OllamaChatMessage(
    [property: JsonPropertyName("role")] string Role,
    [property: JsonPropertyName("content")] string Content
);

public record OllamaChatOptions(
    [property: JsonPropertyName("temperature")] double? Temperature = null,
    [property: JsonPropertyName("top_p")] double? TopP = null,
    [property: JsonPropertyName("top_k")] int? TopK = null,
    [property: JsonPropertyName("num_predict")] int? NumPredict = null,
    [property: JsonPropertyName("num_ctx")] int? NumCtx = null,
    [property: JsonPropertyName("repeat_penalty")] double? RepeatPenalty = null,
    [property: JsonPropertyName("stop")] string[]? Stop = null
);

public record OllamaChatRequest(
    [property: JsonPropertyName("model")] string Model,
    [property: JsonPropertyName("messages")] IReadOnlyList<OllamaChatMessage> Messages,
    [property: JsonPropertyName("options")] OllamaChatOptions? Options = null,
    [property: JsonPropertyName("stream")] bool Stream = false,
    [property: JsonPropertyName("format")] string? Format = "json",
    [property: JsonPropertyName("think")] bool? Think = false
);

public record OllamaChatResponse(
    [property: JsonPropertyName("message")] OllamaChatMessage? Message,
    [property: JsonPropertyName("done")] bool Done,
    [property: JsonPropertyName("done_reason")] string? DoneReason,
    [property: JsonPropertyName("eval_count")] int? EvalCount = null,
    [property: JsonPropertyName("total_duration")] long? TotalDuration = null
);
