namespace CEARCS.Application.Features.Auth.DTOs;

public record LinkTelegramRequest(
    long ChatId = 0,
    string? TelegramUsername = null,
    string? Username = null
);
