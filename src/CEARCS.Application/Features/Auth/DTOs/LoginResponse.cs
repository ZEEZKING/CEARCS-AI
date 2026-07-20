namespace CEARCS.Application.Features.Auth.DTOs;

public record LoginResponse(
    string Token,
    string FullName,
    string MatricNumber,
    DateTime ExpiresAt
);
