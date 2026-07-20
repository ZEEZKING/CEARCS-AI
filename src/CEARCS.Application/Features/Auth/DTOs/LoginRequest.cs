namespace CEARCS.Application.Features.Auth.DTOs;

public record LoginRequest(
    string MatricNumber,
    string Password
);
