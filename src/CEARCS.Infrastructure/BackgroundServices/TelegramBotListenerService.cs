using System;
using System.Threading;
using System.Threading.Tasks;
using CEARCS.Application.Features.Auth.Interfaces;
using CEARCS.Application.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Telegram.Bot;
using Telegram.Bot.Types;

namespace CEARCS.Infrastructure.BackgroundServices;

/// <summary>
/// Background service that listens for Telegram bot updates (specifically /start deep-link commands)
/// to facilitate secure account linking without requiring public webhook configuration.
/// </summary>
public class TelegramBotListenerService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly TelegramSettings _settings;
    private readonly ILogger<TelegramBotListenerService> _logger;

    public TelegramBotListenerService(
        IServiceProvider serviceProvider,
        IOptions<TelegramSettings> options,
        ILogger<TelegramBotListenerService> logger)
    {
        _serviceProvider = serviceProvider;
        _settings = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(_settings.BotToken) || _settings.BotToken.StartsWith("REPLACE"))
        {
            _logger.LogInformation("TelegramBotListenerService: BotToken not configured — skipping background Telegram polling.");
            return;
        }

        if (!_settings.UseLongPolling || _settings.UseWebhook)
        {
            _logger.LogInformation("TelegramBotListenerService: UseLongPolling is false or UseWebhook is true in configuration — long polling is disabled.");
            return;
        }

        _logger.LogInformation("TelegramBotListenerService starting background update receiving for Telegram account linking...");

        var botClient = new TelegramBotClient(_settings.BotToken);

        try
        {
            await botClient.DeleteWebhook(cancellationToken: stoppingToken);
            _logger.LogInformation("TelegramBotListenerService: Successfully removed any existing webhook on Telegram servers before starting long polling.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "TelegramBotListenerService: Note when clearing webhook: {Message}", ex.Message);
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await botClient.ReceiveAsync(
                    updateHandler: HandleUpdateAsync,
                    errorHandler: HandleErrorAsync,
                    cancellationToken: stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "TelegramBotListenerService encountered error in polling loop. Retrying in 5 seconds...");
                await Task.Delay(5000, stoppingToken);
            }
        }
    }

    private async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
    {
        if (update?.Message is not { Text: { } text, Chat: { } chat })
            return;

        if (!text.StartsWith("/start", StringComparison.OrdinalIgnoreCase))
            return;

        using var scope = _serviceProvider.CreateScope();
        var linkingService = scope.ServiceProvider.GetRequiredService<ITelegramLinkingService>();

        await linkingService.ProcessStartCommandAsync(text, chat.Id, chat.Username, cancellationToken);
    }

    private Task HandleErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
    {
        _logger.LogWarning(exception, "TelegramBotListenerService polling error: {Message}", exception.Message);
        return Task.CompletedTask;
    }
}
