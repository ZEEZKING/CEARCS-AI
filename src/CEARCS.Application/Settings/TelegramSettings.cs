namespace CEARCS.Application.Settings;

public class TelegramSettings
{
    public const string SectionName = "Telegram";

    public string BotToken { get; init; } = string.Empty;
    public string BotUsername { get; init; } = string.Empty;

    public bool UseLongPolling { get; init; } = true;

    public bool UseWebhook { get; init; } = false;
}
