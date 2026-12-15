using backend.Application.Common.Exceptions;
using backend.Application.Common.Security;
using backend.Application.DTOs.Auth;
using backend.Application.Interfaces.Repositories;
using backend.Application.Interfaces.Services;
using backend.Domain.Entities;

namespace backend.Application.Services;

public class AuthService : IAuthService
{
    private static readonly TimeSpan VerificationLifetime = TimeSpan.FromHours(24);

    // Move this to configuration later.
    private const string FrontendBaseUrl = "http://localhost:3000";

    private readonly IUserRepository _users;
    private readonly IEmailVerificationTokenRepository _tokens;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IEmailSender _emailSender;

    public AuthService(
        IUserRepository users,
        IEmailVerificationTokenRepository tokens,
        IPasswordHasher passwordHasher,
        IEmailSender emailSender)
    {
        _users = users;
        _tokens = tokens;
        _passwordHasher = passwordHasher;
        _emailSender = emailSender;
    }

    public async Task RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (await _users.EmailExistsAsync(email, cancellationToken))
        {
            throw new ConflictException("An account with this email already exists.");
        }

        // Save the user first. If the token save fails, the user can use resend verification.
        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
            PasswordHash = _passwordHasher.Hash(request.Password)
        };
        await _users.AddAsync(user, cancellationToken);

        // The raw token goes only in the email. The database stores its SHA-256 hash.
        var token = TokenHelper.GenerateToken();
        await _tokens.AddAsync(new EmailVerificationToken
        {
            UserId = user.Id,
            TokenHash = TokenHelper.HashToken(token),
            ExpiresAtUtc = DateTime.UtcNow.Add(VerificationLifetime)
        }, cancellationToken);

        var link = $"{FrontendBaseUrl}/verify-email?token={token}";
        await _emailSender.SendAsync(
            email,
            "Verify your email",
            $"<p>Click the link to verify your email:</p><p><a href=\"{link}\">{link}</a></p>",
            cancellationToken);
    }

    public async Task VerifyEmailAsync(string token, CancellationToken cancellationToken = default)
    {
        var storedToken = await _tokens.GetByTokenHashAsync(TokenHelper.HashToken(token), cancellationToken);

        if (storedToken is null)
        {
            throw new ValidationException("Invalid verification link.");
        }

        if (storedToken.UsedAtUtc is not null)
        {
            throw new ValidationException("This verification link has already been used.");
        }

        if (storedToken.ExpiresAtUtc < DateTime.UtcNow)
        {
            throw new ValidationException("This verification link has expired. Request a new one.");
        }

        var user = await _users.GetByIdAsync(storedToken.UserId, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        // Mark the user as verified first, then mark the token as used.
        var now = DateTime.UtcNow;
        user.IsEmailVerified = true;
        user.EmailVerifiedAtUtc = now;
        user.UpdatedAtUtc = now;
        await _users.UpdateAsync(user, cancellationToken);

        storedToken.UsedAtUtc = now;
        await _tokens.UpdateAsync(storedToken, cancellationToken);
    }
}
