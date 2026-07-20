namespace CEARCS.Application.Features.Auth.DTOs;

public record AdminLoginRequest(
    string Username,
    string Password
);
