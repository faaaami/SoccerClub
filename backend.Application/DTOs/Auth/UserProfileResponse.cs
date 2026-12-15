namespace backend.Application.DTOs.Auth;

public record UserProfileResponse(
    Guid Id,
    string FullName,
    string Email,
    string? PhoneNumber,
    string Role,
    bool IsEmailVerified,
    DateTime? EmailVerifiedAtUtc,
    bool IsActive
);