namespace CEARCS.Application.Features.Auth.DTOs;

public record AdminLoginResponse(
    string Token,
    string Username,
    string Role,
    DateTime ExpiresAt
);
