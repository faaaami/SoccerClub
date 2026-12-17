using backend.Application.Common.Paging;
using backend.Application.DTOs.Admin.Users;

namespace backend.Application.Interfaces.Services;

public interface IAdminUserService
{
    // Role is "User" or "Admin" when given. Verified and active are optional filters.
    Task<PagedResult<AdminUserResponse>> ListAsync(string? search, string? role, bool? verified, bool? active, PageRequest page, CancellationToken cancellationToken = default);
    Task<AdminUserDetailResponse> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AdminUserResponse> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default);
    Task<AdminUserResponse> UpdateAsync(Guid adminUserId, Guid id, UpdateUserRequest request, CancellationToken cancellationToken = default);
    Task<AdminUserResponse> SetStatusAsync(Guid adminUserId, Guid id, bool isActive, CancellationToken cancellationToken = default);
    Task ResendVerificationAsync(Guid id, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid adminUserId, Guid id, CancellationToken cancellationToken = default);
}
