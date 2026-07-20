namespace CEARCS.Application.Settings;

public class OllamaSettings
{
    public const string SectionName = "Ollama";

    public string BaseUrl { get; init; } = "http://localhost:11434";
    public string Model { get; init; } = "gemma4:e2b";
    public double Temperature { get; init; } = 0.1;
    public double TopP { get; init; } = 0.8;
    public int TopK { get; init; } = 20;
    public int MaxTokens { get; init; } = 450;
    public int ContextWindow { get; init; } = 2048;
    public int RequestTimeoutSeconds { get; init; } = 300;
    public double RepeatPenalty { get; init; } = 1.1;
    public string[]? Stop { get; init; } = new[] { "```" };
}
