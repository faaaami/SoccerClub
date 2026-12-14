using backend.Domain.Enums;

namespace backend.Domain.Entities;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string FullName { get; set; } = string.Empty;

    // Stored lowercase. Normalise in the registration service.
    public string Email { get; set; } = string.Empty;

    // Optional. Store in E.164 format, e.g. +971501234567
    public string? PhoneNumber { get; set; }

    // BCrypt hash. Never store the plain password.
    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.User;

    public bool IsEmailVerified { get; set; }
    public DateTime? EmailVerifiedAtUtc { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}