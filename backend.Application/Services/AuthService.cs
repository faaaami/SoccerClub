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
    private static readonly TimeSpan RefreshLifetime = TimeSpan.FromDays(30);
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IRefreshTokenRepository _refreshTokens;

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
        IJwtTokenService jwtTokenService,
        IRefreshTokenRepository refreshTokens)
    {
        _users = users;
        _tokens = tokens;
        _passwordHasher = passwordHasher;
        _emailSender = emailSender;
        _jwtTokenService = jwtTokenService;
        _refreshTokens = refreshTokens;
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
    
    public async Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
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

        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<AuthResult> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var stored = await _refreshTokens.GetByTokenHashAsync(TokenHelper.HashToken(refreshToken), cancellationToken);
        var now = DateTime.UtcNow;

        if (stored is null || stored.RevokedAtUtc is not null || stored.ExpiresAtUtc < now)
        {
            throw new UnauthorizedException("Your session has expired. Please log in again.");
        }

        var user = await _users.GetByIdAsync(stored.UserId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new UnauthorizedException("Your session has expired. Please log in again.");
        }

        // Rotate: the old refresh token is revoked and a new one is issued.
        stored.RevokedAtUtc = now;
        await _refreshTokens.UpdateAsync(stored, cancellationToken);

        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var stored = await _refreshTokens.GetByTokenHashAsync(TokenHelper.HashToken(refreshToken), cancellationToken);

        // Unknown or already revoked tokens are ignored, so logout always looks the same.
        if (stored is null || stored.RevokedAtUtc is not null)
        {
            return;
        }

        stored.RevokedAtUtc = DateTime.UtcNow;
        await _refreshTokens.UpdateAsync(stored, cancellationToken);
    }

    // Creates an access token and a new refresh token. Only the refresh token's hash is stored.
    private async Task<AuthResult> IssueTokensAsync(User user, CancellationToken cancellationToken)
    {
        var (accessToken, accessExpiresAt) = _jwtTokenService.CreateToken(user);

        var refreshToken = TokenHelper.GenerateToken();
        await _refreshTokens.AddAsync(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = TokenHelper.HashToken(refreshToken),
            ExpiresAtUtc = DateTime.UtcNow.Add(RefreshLifetime)
        }, cancellationToken);

        return new AuthResult(
            new LoginResponse(accessToken, accessExpiresAt, user.Email, user.Role.ToString()),
            refreshToken);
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
