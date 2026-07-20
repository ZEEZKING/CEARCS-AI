using System;
using System.Threading;
using System.Threading.Tasks;
using CEARCS.Application.Features.Auth.Interfaces;
using CEARCS.Application.Settings;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Telegram.Bot.Types;

namespace CEARCS.Web.Controllers;

/// <summary>
/// Webhook controller to receive updates from Telegram when configured in production webhook mode.
/// </summary>
[ApiController]
[Route("api/telegram")]
[ApiExplorerSettings(IgnoreApi = true)]
public class TelegramWebhookController : ControllerBase
{
    private readonly ITelegramLinkingService _linkingService;
    private readonly TelegramSettings _settings;
    private readonly ILogger<TelegramWebhookController> _logger;

    public TelegramWebhookController(
        ITelegramLinkingService linkingService,
        IOptions<TelegramSettings> options,
        ILogger<TelegramWebhookController> logger)
    {
        _linkingService = linkingService;
        _settings = options.Value;
        _logger = logger;
    }

    [HttpPost("webhook")]
    public async Task<IActionResult> ReceiveWebhook([FromBody] Update update, CancellationToken cancellationToken)
    {
        if (!_settings.UseWebhook || _settings.UseLongPolling)
        {
            _logger.LogWarning("Telegram webhook endpoint called, but webhook mode is disabled or long polling is active in configuration. Ignoring update.");
            return NotFound(new { message = "Telegram webhook mode is disabled in configuration." });
        }

        if (update?.Message is { Text: { } text, Chat: { } chat } &&
            text.StartsWith("/start", StringComparison.OrdinalIgnoreCase))
        {
            await _linkingService.ProcessStartCommandAsync(text, chat.Id, chat.Username, cancellationToken);
        }

        return Ok();
    }
}
