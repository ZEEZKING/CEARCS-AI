namespace CEARCS.Application.Features.Auth.DTOs;

public record StudentProfileResponse(
    Guid StudentId,
    Guid Id,
    string FullName,
    string MatricNumber,
    string Email,
    string PhoneNumber,
    string? TelegramUsername,
    long? TelegramChatId,
    string Faculty,
    string Department,
    string Level,
    DateTime RegistrationDate,
    DateTime CreatedAt,
    string AccountStatus,
    bool IsActive,
    bool IsTelegramLinked,
    bool IsPushEnabled,
    bool HasDeviceToken,
    string? CurrentDevicePlatform
);
