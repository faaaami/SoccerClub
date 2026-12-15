namespace backend.Application.DTOs.Auth;

public record LoginResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    string Email,
    string Role
);
