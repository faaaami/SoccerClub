using backend.Application.Common.Paging;
using System.Text.RegularExpressions;
using backend.Application.Common.Exceptions;
using backend.Application.DTOs.Admin.Users;
using backend.Application.Interfaces.Repositories;
using backend.Application.Interfaces.Services;
using backend.Domain.Entities;
using backend.Domain.Enums;

namespace backend.Application.Services;

public class AdminUserService : IAdminUserService
{
    private const int NameMaxLength = 150;
    private const int EmailMaxLength = 256;
    private const int PasswordMinLength = 8;
    private const int PasswordMaxLength = 72; // BCrypt only uses the first 72 bytes

    // Same rule as registration.
    private static readonly Regex PhoneRegex = new(@"^\+[1-9]\d{7,14}$");

    private readonly IUserRepository _users;
    private readonly IAdminUserRepository _admins;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IAuthService _auth;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAdminBookingService _bookings;
    private readonly ITransactionRunner _transactions;

    public AdminUserService(
        IUserRepository users,
        IAdminUserRepository admins,
        IRefreshTokenRepository refreshTokens,
        IAuthService auth,
        IPasswordHasher passwordHasher,
        IAdminBookingService bookings,
        ITransactionRunner transactions)
    {
        _users = users;
        _admins = admins;
        _refreshTokens = refreshTokens;
        _auth = auth;
        _passwordHasher = passwordHasher;
        _bookings = bookings;
        _transactions = transactions;
    }

    public async Task<PagedResult<AdminUserResponse>> ListAsync(string? search, string? role, bool? verified, bool? active, PageRequest page, CancellationToken cancellationToken = default)
    {
        var filter = new AdminUserFilter(search, ParseRole(role), verified, active);
        var rows = await _admins.SearchAsync(filter, page, cancellationToken);
        return rows.Map(ToResponse);
    }

    public async Task<AdminUserDetailResponse> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var row = await _admins.GetRowAsync(id, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        // Every booking for this user, in time order. The admin booking list already has the right shape.
        var bookings = await _bookings.ListAsync(null, null, id, null, null, cancellationToken);
        return new AdminUserDetailResponse(ToResponse(row), bookings);
    }

    public async Task<AdminUserResponse> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        var fullName = ValidateFullName(request.FullName);
        var email = ValidateEmail(request.Email);
        var phone = ValidatePhone(request.PhoneNumber);
        ValidatePassword(request.Password);
        var role = ParseRole(request.Role) ?? throw new ValidationException("Role must be User or Admin.");

        if (await _users.EmailExistsAsync(email, cancellationToken))
        {
            throw new ConflictException("An account with this email already exists.");
        }

        var now = DateTime.UtcNow;
        var user = new User
        {
            FullName = fullName,
            Email = email,
            PhoneNumber = phone,
            PasswordHash = _passwordHasher.Hash(request.Password),
            Role = role,
            IsActive = true,
            IsEmailVerified = request.MarkEmailVerified,
            EmailVerifiedAtUtc = request.MarkEmailVerified ? now : null
        };
        await _users.AddAsync(user, cancellationToken);

        // Unless the admin marked the email as verified, send the usual verification email.
        if (!request.MarkEmailVerified)
        {
            await _auth.ResendVerificationAsync(email, cancellationToken);
        }

        return ToResponse(await Reload(user.Id, cancellationToken));
    }

    public Task<AdminUserResponse> UpdateAsync(Guid adminUserId, Guid id, UpdateUserRequest request, CancellationToken cancellationToken = default) =>
        _transactions.ExecuteAsync(async () =>
        {
            // Lock admins first, then read the user, so the last-admin check sees the latest roles.
            await _admins.LockAdminsAsync(cancellationToken);

            var user = await _users.GetByIdAsync(id, cancellationToken)
                ?? throw new NotFoundException("User not found.");

            var fullName = ValidateFullName(request.FullName);
            var phone = ValidatePhone(request.PhoneNumber);
            var role = ParseRole(request.Role) ?? throw new ValidationException("Role must be User or Admin.");

            if (user.Role == UserRole.Admin && role != UserRole.Admin)
            {
                if (id == adminUserId)
                {
                    throw new ConflictException("You can't remove your own admin role.");
                }

                // Only an active admin counts toward the "at least one admin" rule.
                if (user.IsActive)
                {
                    await EnsureAnotherActiveAdminAsync(id, cancellationToken);
                }
            }

            user.FullName = fullName;
            user.PhoneNumber = phone;
            user.Role = role;
            user.UpdatedAtUtc = DateTime.UtcNow;
            await _users.UpdateAsync(user, cancellationToken);

            return ToResponse(await Reload(id, cancellationToken));
        }, cancellationToken);

    public Task<AdminUserResponse> SetStatusAsync(Guid adminUserId, Guid id, bool isActive, CancellationToken cancellationToken = default) =>
        _transactions.ExecuteAsync(async () =>
        {
            await _admins.LockAdminsAsync(cancellationToken);

            var user = await _users.GetByIdAsync(id, cancellationToken)
                ?? throw new NotFoundException("User not found.");

            if (!isActive)
            {
                if (id == adminUserId)
                {
                    throw new ConflictException("You can't deactivate your own account.");
                }

                if (user.Role == UserRole.Admin && user.IsActive)
                {
                    await EnsureAnotherActiveAdminAsync(id, cancellationToken);
                }
            }

            if (user.IsActive == isActive)
            {
                return ToResponse(await Reload(id, cancellationToken));
            }

            var now = DateTime.UtcNow;
            user.IsActive = isActive;
            user.UpdatedAtUtc = now;
            await _users.UpdateAsync(user, cancellationToken);

            // A deactivated user is logged out everywhere: their refresh tokens are revoked.
            if (!isActive)
            {
                await _refreshTokens.RevokeAllForUserAsync(id, now, cancellationToken);
            }

            return ToResponse(await Reload(id, cancellationToken));
        }, cancellationToken);

    public async Task ResendVerificationAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await _users.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        if (user.IsEmailVerified)
        {
            throw new ConflictException("This email is already verified.");
        }

        await _auth.ResendVerificationAsync(user.Email, cancellationToken);
    }

    public async Task DeleteAsync(Guid adminUserId, Guid id, CancellationToken cancellationToken = default)
    {
        if (id == adminUserId)
        {
            throw new ConflictException("You can't delete your own account.");
        }

        await _transactions.ExecuteAsync(async () =>
        {
            await _admins.LockAdminsAsync(cancellationToken);

            var user = await _users.GetByIdAsync(id, cancellationToken)
                ?? throw new NotFoundException("User not found.");

            if (user.Role == UserRole.Admin && user.IsActive)
            {
                await EnsureAnotherActiveAdminAsync(id, cancellationToken);
            }

            // Bookings and blocks must stay on record, so a user with any of them can't be deleted.
            if (await _admins.HasLinkedRecordsAsync(id, cancellationToken))
            {
                throw new ConflictException("This user has bookings or created blocks, so they can't be deleted. Deactivate the account instead.");
            }

            // Verification and refresh tokens are removed by the database (cascade).
            await _users.DeleteAsync(user, cancellationToken);
            return true;
        }, cancellationToken);
    }

    private async Task EnsureAnotherActiveAdminAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (await _admins.CountOtherActiveAdminsAsync(userId, cancellationToken) == 0)
        {
            throw new ConflictException("At least one active admin must remain.");
        }
    }

    private async Task<AdminUserRow> Reload(Guid id, CancellationToken cancellationToken) =>
        await _admins.GetRowAsync(id, cancellationToken) ?? throw new NotFoundException("User not found.");

    // Empty means no role. Anything else must be a known role name, ignoring case.
    private static UserRole? ParseRole(string? role)
    {
        if (string.IsNullOrWhiteSpace(role))
        {
            return null;
        }

        if (Enum.TryParse<UserRole>(role.Trim(), ignoreCase: true, out var parsed) && Enum.IsDefined(parsed))
        {
            return parsed;
        }

        throw new ValidationException("Role must be User or Admin.");
    }

    private static string ValidateFullName(string? fullName)
    {
        var trimmed = fullName?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            throw new ValidationException("Full name is required.");
        }

        if (trimmed.Length > NameMaxLength)
        {
            throw new ValidationException($"Full name must be at most {NameMaxLength} characters.");
        }

        return trimmed;
    }

    private static string ValidateEmail(string? email)
    {
        var normalized = email?.Trim().ToLowerInvariant() ?? string.Empty;
        if (normalized.Length == 0)
        {
            throw new ValidationException("Email is required.");
        }

        if (normalized.Length > EmailMaxLength)
        {
            throw new ValidationException($"Email must be at most {EmailMaxLength} characters.");
        }

        if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(normalized))
        {
            throw new ValidationException("Enter a valid email address.");
        }

        return normalized;
    }

    private static string? ValidatePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return null;
        }

        var trimmed = phone.Trim();
        if (!PhoneRegex.IsMatch(trimmed))
        {
            throw new ValidationException("Use international format, for example +971501234567.");
        }

        return trimmed;
    }

    private static void ValidatePassword(string? password)
    {
        if (string.IsNullOrEmpty(password))
        {
            throw new ValidationException("Password is required.");
        }

        if (password.Length < PasswordMinLength || password.Length > PasswordMaxLength)
        {
            throw new ValidationException($"Password must be {PasswordMinLength} to {PasswordMaxLength} characters.");
        }

        if (!password.Any(char.IsLetter))
        {
            throw new ValidationException("Password must contain a letter.");
        }

        if (!password.Any(char.IsDigit))
        {
            throw new ValidationException("Password must contain a number.");
        }
    }

    private static AdminUserResponse ToResponse(AdminUserRow row)
    {
        var u = row.User;
        return new AdminUserResponse(
            u.Id,
            u.FullName,
            u.Email,
            u.PhoneNumber,
            u.Role.ToString(),
            u.IsEmailVerified,
            u.EmailVerifiedAtUtc,
            u.IsActive,
            u.CreatedAtUtc,
            row.BookingCount);
    }
}
