namespace backend.Application.DTOs.Auth;

public record LoginResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    string RefreshToken,
    string Email,
    string Role
);
