namespace CEARCS.Application.Features.DeviceTokens.DTOs;

public record AdminDeviceTokenResponse(
    string StudentName,
    string MatricNumber,
    string Platform,
    DateTime CreatedAt,
    DateTime LastUpdated
);
