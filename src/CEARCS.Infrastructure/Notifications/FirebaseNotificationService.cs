using CEARCS.Application.Features.Notifications.Interfaces;
using CEARCS.Application.Interfaces;
using CEARCS.Application.Settings;
using CEARCS.Domain.Entities;
using CEARCS.Domain.Enums;
using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Telegram.Bot;

namespace CEARCS.Infrastructure.Notifications;

/// <summary>
/// Production notification service using Firebase Cloud Messaging and Telegram Bot API.
/// Firebase: multicast push to device tokens.
/// Telegram: per-student message via TelegramChatId stored on Student entity.
/// </summary>
public class FirebaseNotificationService : INotificationService
{
    private readonly FirebaseSettings _firebaseSettings;
    private readonly TelegramSettings _telegramSettings;
    private readonly IRepository<DeviceToken> _deviceTokenRepository;
    private readonly IRepository<Student> _studentRepository;
    private readonly ILogger<FirebaseNotificationService> _logger;
    private string? _cachedBotUsername;

    // FCM limit per multicast call
    private const int FcmBatchSize = 500;

    public static void InitializeOnce(IConfiguration configuration)
    {
        if (FirebaseApp.DefaultInstance is not null)
            return;

        var section = configuration.GetSection(FirebaseSettings.SectionName);
        var credPath = section["CredentialsPath"];
        var projectId = section["ProjectId"];

        if (string.IsNullOrWhiteSpace(credPath) || credPath.StartsWith("REPLACE"))
            return;

        try
        {
            if (!Path.IsPathRooted(credPath))
            {
                if (File.Exists(Path.Combine(AppContext.BaseDirectory, credPath)))
                    credPath = Path.Combine(AppContext.BaseDirectory, credPath);
                else if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), credPath)))
                    credPath = Path.Combine(Directory.GetCurrentDirectory(), credPath);
                else if (File.Exists(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", credPath)))
                    credPath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", credPath);
            }

            if (File.Exists(credPath))
            {
                FirebaseApp.Create(new AppOptions
                {
                    Credential = GoogleCredential.FromFile(credPath),
                    ProjectId = projectId
                });
            }
        }
        catch
        {
            // Will be logged when service is resolved if it failed
        }
    }

    public FirebaseNotificationService(
        IOptions<FirebaseSettings> firebaseOptions,
        IOptions<TelegramSettings> telegramOptions,
        IRepository<DeviceToken> deviceTokenRepository,
        IRepository<Student> studentRepository,
        ILogger<FirebaseNotificationService> logger)
    {
        _firebaseSettings = firebaseOptions.Value;
        _telegramSettings = telegramOptions.Value;
        _deviceTokenRepository = deviceTokenRepository;
        _studentRepository = studentRepository;
        _logger = logger;

        EnsureFirebaseInitialized();
    }

    // ── Firebase ──────────────────────────────────────────────────────────────

    public async Task SendPushNotificationAsync(
        IEnumerable<string> deviceTokens,
        string title,
        string body,
        CancellationToken cancellationToken = default)
    {
        var tokenList = deviceTokens.Where(t => !string.IsNullOrWhiteSpace(t)).Distinct().ToList();
        if (tokenList.Count == 0)
        {
            _logger.LogDebug("SendPushNotificationAsync called with no tokens — skipping.");
            return;
        }

        int totalSent = 0;
        int totalFailed = 0;
        int totalRemoved = 0;

        // FCM multicast supports max 500 tokens per call — batch if needed
        var batches = tokenList
            .Select((t, i) => (t, i))
            .GroupBy(x => x.i / FcmBatchSize)
            .Select(g => g.Select(x => x.t).ToList());

        foreach (var batch in batches)
        {
            try
            {
                var message = new MulticastMessage
                {
                    Tokens = batch,
                    Notification = new Notification { Title = title, Body = body },
                    Android = new AndroidConfig
                    {
                        Priority = Priority.High,
                        Notification = new AndroidNotification
                        {
                            Title = title,
                            Body = body,
                            Sound = "default"
                        }
                    },
                    Apns = new ApnsConfig
                    {
                        Aps = new Aps { Badge = 1, Sound = "default" }
                    }
                };

                var response = await FirebaseMessaging.DefaultInstance
                    .SendEachForMulticastAsync(message, cancellationToken);

                totalSent += response.SuccessCount;
                int failures = response.FailureCount;
                totalFailed += failures;

                _logger.LogInformation(
                    "FCM multicast batch: {Success} succeeded, {Failure} failed out of {Total} tokens.",
                    response.SuccessCount, failures, batch.Count);

                if (failures > 0)
                {
                    for (int i = 0; i < response.Responses.Count; i++)
                    {
                        var r = response.Responses[i];
                        if (!r.IsSuccess)
                        {
                            var ex = r.Exception;
                            var errorCode = ex?.MessagingErrorCode.ToString() ?? "";
                            var errorMsg = ex?.Message ?? "";

                            _logger.LogWarning(
                                "FCM delivery failed for token index {Index} ({Token}): {Error} (Code: {Code})",
                                i, batch[i], errorMsg, errorCode);

                            if (errorCode == "Unregistered" ||
                                errorCode == "InvalidArgument" ||
                                errorMsg.Contains("Unregistered", StringComparison.OrdinalIgnoreCase) ||
                                errorMsg.Contains("InvalidRegistration", StringComparison.OrdinalIgnoreCase) ||
                                errorMsg.Contains("NotFound", StringComparison.OrdinalIgnoreCase) ||
                                errorMsg.Contains("not found", StringComparison.OrdinalIgnoreCase) ||
                                errorMsg.Contains("invalid", StringComparison.OrdinalIgnoreCase))
                            {
                                var failedToken = batch[i];
                                var existingToken = await _deviceTokenRepository.GetBySpecAsync(
                                    dt => dt.Token == failedToken, cancellationToken);

                                if (existingToken != null)
                                {
                                    await _deviceTokenRepository.DeleteAsync(existingToken, cancellationToken);
                                    totalRemoved++;
                                    _logger.LogInformation("Removed invalid/expired token from repository: {Token}", failedToken);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Never let notification failure break the primary flow
                _logger.LogError(ex, "FCM batch send failed. Title={Title} | Batch size={Size}", title, batch.Count);
                totalFailed += batch.Count;
            }
        }

        _logger.LogInformation(
            "Push notification completed. Sent={Sent}, Failed={Failed}, RemovedTokens={Removed}",
            totalSent, totalFailed, totalRemoved);
    }

    // ── Telegram ─────────────────────────────────────────────────────────────

    public async Task SendTelegramMessageAsync(
        string telegramUsername,
        string message,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_telegramSettings.BotToken) ||
            _telegramSettings.BotToken.StartsWith("REPLACE"))
        {
            _logger.LogWarning("Telegram BotToken not configured — skipping Telegram notification to {Target}.", telegramUsername);
            return;
        }

        try
        {
            var bot = new Telegram.Bot.TelegramBotClient(_telegramSettings.BotToken);

            Telegram.Bot.Types.ChatId targetChatId;
            if (long.TryParse(telegramUsername, out var numChatId))
            {
                targetChatId = numChatId;
            }
            else
            {
                var username = telegramUsername.Trim();
                targetChatId = username.StartsWith("@") ? username : "@" + username;
            }

            await bot.SendMessage(targetChatId, message, cancellationToken: cancellationToken);
            _logger.LogInformation("Telegram message sent successfully to {Target}.", telegramUsername);
        }
        catch (Telegram.Bot.Exceptions.ApiRequestException ex)
        {
            string logMsg = ex.ErrorCode == 400 && ex.Message.Contains("chat not found", StringComparison.OrdinalIgnoreCase)
                ? "Student has not started the Telegram bot yet."
                : "Telegram API error when sending.";
            _logger.LogWarning(
                ex,
                "{LogMsg} Target={Target} (ErrorCode: {Code}): {Message}. Handled gracefully without crashing alert pipeline.",
                logMsg, telegramUsername, ex.ErrorCode, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Telegram delivery failed for {Target}: {Message}. Handled gracefully without crashing alert pipeline.",
                telegramUsername, ex.Message);
        }
    }

    // ── Broadcast (Firebase + Telegram combined) ──────────────────────────────

    public async Task BroadcastEmergencyNotificationAsync(
        EmergencyAlert alert,
        AlertType alertType,
        CancellationToken cancellationToken = default)
    {
        var students = await _studentRepository.GetAllBySpecAsync(s => s.IsActive, cancellationToken);

        var allTokens = new List<string>();

        foreach (var student in students)
        {
            // Collect push tokens
            var tokens = await _deviceTokenRepository.GetAllBySpecAsync(
                dt => dt.StudentId == student.Id, cancellationToken);
            allTokens.AddRange(tokens.Select(t => t.Token));

            // Send Telegram to students with a linked ChatId or username
            if ((student.TelegramChatId.HasValue && student.TelegramChatId.Value > 0) ||
                !string.IsNullOrWhiteSpace(student.TelegramUsername))
            {
                await SendTelegramToStudentAsync(
                    student,
                    BuildEmergencyMessage(alert, alertType),
                    cancellationToken);
            }
        }

        if (allTokens.Count > 0)
        {
            await SendPushNotificationAsync(
                allTokens,
                $"🚨 EMERGENCY: {alertType}",
                $"An emergency has been reported on campus. Please follow safety protocols immediately.",
                cancellationToken);
        }
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private async Task SendTelegramToStudentAsync(Student student, string message, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_telegramSettings.BotToken) ||
            _telegramSettings.BotToken.StartsWith("REPLACE"))
        {
            _logger.LogWarning("Telegram BotToken not configured — skipping Telegram notification to StudentId={StudentId}.", student.Id);
            return;
        }

        string botUsername = _cachedBotUsername ?? "UnknownBot";
        string destinationType;
        Telegram.Bot.Types.ChatId targetChatId;

        if (student.TelegramChatId.HasValue && student.TelegramChatId.Value > 0)
        {
            destinationType = "ChatId";
            targetChatId = student.TelegramChatId.Value;
        }
        else if (!string.IsNullOrWhiteSpace(student.TelegramUsername))
        {
            destinationType = "Username";
            var username = student.TelegramUsername.Trim();
            targetChatId = username.StartsWith("@") ? username : "@" + username;
        }
        else
        {
            return;
        }

        try
        {
            var bot = new Telegram.Bot.TelegramBotClient(_telegramSettings.BotToken);
            if (_cachedBotUsername == null)
            {
                try
                {
                    var me = await bot.GetMe(cancellationToken);
                    _cachedBotUsername = me.Username;
                    botUsername = _cachedBotUsername ?? "UnknownBot";
                }
                catch
                {
                    botUsername = "UnknownBot";
                }
            }

            await bot.SendMessage(targetChatId, message, cancellationToken: cancellationToken);

            _logger.LogInformation(
                "Telegram notification delivered. StudentId={StudentId}, StudentName={StudentName}, TelegramChatId={TelegramChatId}, TelegramUsername={TelegramUsername}, DestinationType={DestinationType}, BotUsername={BotUsername}, SendResult={SendResult}, TelegramErrorCode={TelegramErrorCode}, TelegramDescription={TelegramDescription}",
                student.Id, student.FullName, student.TelegramChatId, student.TelegramUsername, destinationType, botUsername, "Success", null, "OK");
        }
        catch (Telegram.Bot.Exceptions.ApiRequestException ex)
        {
            string logMessage = ex.ErrorCode == 400 && ex.Message.Contains("chat not found", StringComparison.OrdinalIgnoreCase)
                ? "Student has not started the Telegram bot yet."
                : "Telegram delivery failed with API error.";

            _logger.LogWarning(
                ex,
                "{LogMsg} StudentId={StudentId}, StudentName={StudentName}, TelegramChatId={TelegramChatId}, TelegramUsername={TelegramUsername}, DestinationType={DestinationType}, BotUsername={BotUsername}, SendResult={SendResult}, TelegramErrorCode={TelegramErrorCode}, TelegramDescription={TelegramDescription}",
                logMessage, student.Id, student.FullName, student.TelegramChatId, student.TelegramUsername, destinationType, botUsername, "Failed", ex.ErrorCode, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Telegram delivery failed for StudentId={StudentId}. StudentName={StudentName}, TelegramChatId={TelegramChatId}, TelegramUsername={TelegramUsername}, DestinationType={DestinationType}, BotUsername={BotUsername}, SendResult={SendResult}, TelegramErrorCode={TelegramErrorCode}, TelegramDescription={TelegramDescription}. Handled gracefully without crashing alert pipeline.",
                student.Id, student.FullName, student.TelegramChatId, student.TelegramUsername, destinationType, botUsername, "Failed", null, ex.Message);
        }
    }

    private async Task SendTelegramByChatIdAsync(long chatId, string message, CancellationToken cancellationToken)
    {
        await SendTelegramMessageAsync(chatId.ToString(), message, cancellationToken);
    }

    private static string BuildEmergencyMessage(EmergencyAlert alert, AlertType alertType)
    {
        var nigeriaTimeZone = TimeZoneInfo.FindSystemTimeZoneById(
            OperatingSystem.IsWindows()
                ? "W. Central Africa Standard Time"
                : "Africa/Lagos");

        var localTime = TimeZoneInfo.ConvertTimeFromUtc(alert.CreatedAt, nigeriaTimeZone);

        return $"""
            🚨 CAMPUS EMERGENCY ALERT 🚨

            Type: {alertType}

            📍 Location:
            https://www.google.com/maps?q={alert.Latitude:F6},{alert.Longitude:F6}

            🕒 Time: {localTime:yyyy-MM-dd HH:mm:ss} WAT

            Please follow all safety protocols immediately.
            """;
    }

    private void EnsureFirebaseInitialized()
    {
        if (FirebaseApp.DefaultInstance is not null)
            return; // Already initialized (idempotent)

        if (string.IsNullOrWhiteSpace(_firebaseSettings.CredentialsPath) ||
            _firebaseSettings.CredentialsPath.StartsWith("REPLACE"))
        {
            _logger.LogWarning(
                "Firebase CredentialsPath not configured. Push notifications will be skipped.");
            return;
        }

        try
        {
            var credPath = _firebaseSettings.CredentialsPath;
            if (!Path.IsPathRooted(credPath))
            {
                if (File.Exists(Path.Combine(AppContext.BaseDirectory, credPath)))
                    credPath = Path.Combine(AppContext.BaseDirectory, credPath);
                else if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), credPath)))
                    credPath = Path.Combine(Directory.GetCurrentDirectory(), credPath);
                else if (File.Exists(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", credPath)))
                    credPath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", credPath);
            }

            FirebaseApp.Create(new AppOptions
            {
                Credential = GoogleCredential.FromFile(credPath),
                ProjectId = _firebaseSettings.ProjectId
            });

            _logger.LogInformation("Firebase initialized. ProjectId={ProjectId}", _firebaseSettings.ProjectId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Firebase initialization failed. Push notifications will be unavailable.");
        }
    }
}
