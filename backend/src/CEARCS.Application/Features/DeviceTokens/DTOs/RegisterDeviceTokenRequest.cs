namespace CEARCS.Application.Features.DeviceTokens.DTOs;

public record RegisterDeviceTokenRequest(
    string Token,
    string Platform  // "android" | "ios" | "web"
);
