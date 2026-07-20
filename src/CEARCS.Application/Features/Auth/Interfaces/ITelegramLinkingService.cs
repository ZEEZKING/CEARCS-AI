using System;
using System.Threading;
using System.Threading.Tasks;

namespace CEARCS.Application.Features.Auth.Interfaces;

public interface ITelegramLinkingService
{
    string GenerateTelegramLinkToken(Guid studentId);
    string GetDeepLinkUrl(Guid studentId, string? botUsername = null);
    bool ValidateTelegramLinkToken(string token, out Guid studentId);
    Task<bool> ProcessStartCommandAsync(string text, long chatId, string? username, CancellationToken cancellationToken = default);
}
