namespace backend.Domain.Entities;

// A one-time link for setting a new password. Works once, for a short time.
public class PasswordResetToken
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    // SHA-256 hash of the token. The raw token is only sent by email, never stored.
    public string TokenHash { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }

    // Set when the link is used, or when a newer link or a password change replaces it.
    public DateTime? UsedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
