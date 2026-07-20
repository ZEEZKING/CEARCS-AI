using CEARCS.Domain.Entities;
using CEARCS.Domain.Enums;

namespace CEARCS.Application.Features.Notifications.Interfaces;

public interface INotificationService
{
    /// <summary>Sends a Firebase push notification to a list of device tokens.</summary>
    Task SendPushNotificationAsync(
        IEnumerable<string> deviceTokens,
        string title,
        string body,
        CancellationToken cancellationToken = default);

    /// <summary>Sends a Telegram message to a Telegram username.</summary>
    Task SendTelegramMessageAsync(
        string telegramUsername,
        string message,
        CancellationToken cancellationToken = default);

    /// <summary>Broadcasts an emergency alert notification to all relevant parties.</summary>
    Task BroadcastEmergencyNotificationAsync(
        EmergencyAlert alert,
        AlertType alertType,
        CancellationToken cancellationToken = default);
}
