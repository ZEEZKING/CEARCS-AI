using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CEARCS.Application.Features.Auth.Interfaces;
using CEARCS.Application.Interfaces;
using CEARCS.Application.Settings;
using CEARCS.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Telegram.Bot;

namespace CEARCS.Application.Features.Auth.Implementation;

public class TelegramLinkingService : ITelegramLinkingService
{
    private readonly IRepository<Student> _studentRepository;
    private readonly JwtSettings _jwtSettings;
    private readonly TelegramSettings _telegramSettings;
    private readonly ILogger<TelegramLinkingService> _logger;

    public TelegramLinkingService(
        IRepository<Student> studentRepository,
        IOptions<JwtSettings> jwtOptions,
        IOptions<TelegramSettings> telegramOptions,
        ILogger<TelegramLinkingService> logger)
    {
        _studentRepository = studentRepository;
        _jwtSettings = jwtOptions.Value;
        _telegramSettings = telegramOptions.Value;
        _logger = logger;
    }

    public string GenerateTelegramLinkToken(Guid studentId)
    {
        string payload = studentId.ToString("N");
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
        byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        string signature = Convert.ToHexString(hash).ToLowerInvariant()[..16];
        return $"{payload}_{signature}";
    }

    public string GetDeepLinkUrl(Guid studentId, string? botUsername = null)
    {
        string token = GenerateTelegramLinkToken(studentId);
        string botName = !string.IsNullOrWhiteSpace(botUsername) ? botUsername : _telegramSettings.BotUsername;
        if (string.IsNullOrWhiteSpace(botName))
        {
            throw new InvalidOperationException("Telegram BotUsername is not configured. Please specify BotUsername in configuration.");
        }
        botName = botName.Trim().TrimStart('@');
        string url = $"https://t.me/{botName}?start={token}";
        _logger.LogInformation("Generated Telegram deep-link URL for StudentId {StudentId}: {Url}", studentId, url);
        return url;
    }

    public bool ValidateTelegramLinkToken(string token, out Guid studentId)
    {
        studentId = Guid.Empty;
        if (string.IsNullOrWhiteSpace(token))
            return false;

        var parts = token.Split('_');
        if (parts.Length != 2)
            return false;

        string payload = parts[0];
        string providedSig = parts[1];

        if (!Guid.TryParseExact(payload, "N", out var parsedId))
            return false;

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
        byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        string expectedSig = Convert.ToHexString(hash).ToLowerInvariant()[..16];

        if (!string.Equals(providedSig, expectedSig, StringComparison.OrdinalIgnoreCase))
            return false;

        studentId = parsedId;
        return true;
    }

    public async Task<bool> ProcessStartCommandAsync(string text, long chatId, string? username, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        string token = text.Trim();
        if (token.StartsWith("/start", StringComparison.OrdinalIgnoreCase))
        {
            var parts = token.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2)
            {
                _logger.LogWarning("Telegram /start received from ChatId {ChatId} without deep-link token.", chatId);
                await SendTelegramReplyAsync(chatId, "⚠️ Please use the Telegram linking link from your CEARCS student dashboard to link your account.", cancellationToken);
                return false;
            }
            token = parts[1].Trim();
        }

        if (!ValidateTelegramLinkToken(token, out var studentId))
        {
            _logger.LogWarning("Invalid or altered Telegram deep-link token received from ChatId {ChatId}.", chatId);
            await SendTelegramReplyAsync(chatId, "⚠️ Invalid or expired linking token. Please start the linking process from your CEARCS student dashboard.", cancellationToken);
            return false;
        }

        var student = await _studentRepository.GetAsync(studentId, cancellationToken);
        if (student == null)
        {
            _logger.LogWarning("StudentId {StudentId} not found for Telegram linking from ChatId {ChatId}.", studentId, chatId);
            await SendTelegramReplyAsync(chatId, "⚠️ Student account not found. Please log in to CEARCS again.", cancellationToken);
            return false;
        }

        student.TelegramChatId = chatId;
        if (!string.IsNullOrWhiteSpace(username))
        {
            student.TelegramUsername = username.Trim().TrimStart('@');
        }
        student.UpdatedAt = DateTime.UtcNow;
        await _studentRepository.UpdateAsync(student, cancellationToken);

        _logger.LogInformation("Successfully linked Telegram ChatId {ChatId} (Username: {Username}) to Student {StudentId} ({FullName}) via secure HMAC token.",
            chatId, student.TelegramUsername, student.Id, student.FullName);

        await SendTelegramReplyAsync(chatId, $"✅ Hello {student.FullName}! Your Telegram account has been successfully linked to CEARCS. You will receive emergency campus alerts here.", cancellationToken);
        return true;
    }

    private async Task SendTelegramReplyAsync(long chatId, string message, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_telegramSettings.BotToken) || _telegramSettings.BotToken.StartsWith("REPLACE"))
            return;

        try
        {
            var bot = new Telegram.Bot.TelegramBotClient(_telegramSettings.BotToken);
            await bot.SendMessage(chatId, message, cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send confirmation message to Telegram ChatId {ChatId}.", chatId);
        }
    }
}
