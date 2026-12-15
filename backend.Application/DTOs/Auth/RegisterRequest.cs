namespace backend.Application.DTOs.Auth;

public record RegisterRequest(
    string FullName,
    string Email,
    string? PhoneNumber,
    string Password
);
