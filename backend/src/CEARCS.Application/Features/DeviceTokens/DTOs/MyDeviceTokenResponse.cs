namespace CEARCS.Application.Features.DeviceTokens.DTOs;

public record MyDeviceTokenResponse(
    string Token,
    string Platform,
    DateTime RegisteredAt
);
