using backend.Application.DTOs.Admin.Bookings;

namespace backend.Application.DTOs.Admin.Users;

public record AdminUserResponse(
    Guid Id,
    string FullName,
    string Email,
    string? PhoneNumber,
    string Role,
    bool IsEmailVerified,
    DateTime? EmailVerifiedAtUtc,
    bool IsActive,
    DateTime CreatedAtUtc,
    int BookingCount
);

public record AdminUserDetailResponse(
    AdminUserResponse User,
    IReadOnlyList<AdminBookingResponse> Bookings
);

public record CreateUserRequest(
    string FullName,
    string Email,
    string? PhoneNumber,
    string Password,
    string Role,
    bool MarkEmailVerified
);

// Email can't be changed here, so logins stay stable.
public record UpdateUserRequest(
    string FullName,
    string? PhoneNumber,
    string Role
);

public record SetUserStatusRequest(bool IsActive);
