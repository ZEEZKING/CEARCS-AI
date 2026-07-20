namespace CEARCS.Application.Features.Auth.DTOs;

public record RegisterStudentRequest(
    string MatricNumber,
    string FullName,
    string Email,
    string PhoneNumber,
    string? TelegramUsername,
    long? TelegramChatId,
    string Password
);
