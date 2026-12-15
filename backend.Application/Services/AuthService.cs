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
    private readonly IJwtTokenService _jwtTokenService;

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
        IEmailSender emailSender,
        IJwtTokenService jwtTokenService)
    {
        _users = users;
        _tokens = tokens;
        _passwordHasher = passwordHasher;
        _emailSender = emailSender;
        _jwtTokenService = jwtTokenService;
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
    
    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _users.GetByEmailAsync(email, cancellationToken);

        // Same message for an unknown email and a wrong password, so attackers can't tell which emails exist.
        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedException("Invalid email or password.");
        }

        if (!user.IsActive)
        {
            throw new UnauthorizedException("This account is deactivated.");
        }

        var (token, expiresAt) = _jwtTokenService.CreateToken(user);
        return new LoginResponse(token, expiresAt, user.Email, user.Role.ToString());
    }

    public async Task ResendVerificationAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await _users.GetByEmailAsync(normalizedEmail, cancellationToken);

        // Do nothing for unknown or already verified emails. The caller gets the same response either way.
        if (user is null || user.IsEmailVerified)
        {
            return;
        }

        var token = TokenHelper.GenerateToken();
        await _tokens.AddAsync(new EmailVerificationToken
        {
            UserId = user.Id,
            TokenHash = TokenHelper.HashToken(token),
            ExpiresAtUtc = DateTime.UtcNow.Add(VerificationLifetime)
        }, cancellationToken);

        var link = $"{FrontendBaseUrl}/verify-email?token={token}";
        await _emailSender.SendAsync(
            user.Email,
            "Verify your email",
            $"<p>Click the link to verify your email:</p><p><a href=\"{link}\">{link}</a></p>",
            cancellationToken);
    }

    public async Task<UserProfileResponse> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        return new UserProfileResponse(
            user.Id,
            user.FullName,
            user.Email,
            user.PhoneNumber,
            user.Role.ToString(),
            user.IsEmailVerified,
            user.EmailVerifiedAtUtc,
            user.IsActive);
    }
}
