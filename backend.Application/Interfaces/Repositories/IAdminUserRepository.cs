using backend.Application.Common.Paging;
using backend.Domain.Entities;

namespace backend.Application.Interfaces.Repositories;

public record AdminUserRow(User User, int BookingCount);

// Search filters for the users list. Null means "don't filter on this".
public record AdminUserFilter(string? Search, backend.Domain.Enums.UserRole? Role, bool? IsEmailVerified, bool? IsActive);

public interface IAdminUserRepository
{
    // Ordered by name, then Id so the order is unique across pages.
    Task<PagedResult<AdminUserRow>> SearchAsync(AdminUserFilter filter, PageRequest page, CancellationToken cancellationToken = default);
    Task<AdminUserRow?> GetRowAsync(Guid id, CancellationToken cancellationToken = default);

    // True if the user has any booking (as customer or as the admin who cancelled it) or created a block.
    Task<bool> HasLinkedRecordsAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<int> CountOtherActiveAdminsAsync(Guid userId, CancellationToken cancellationToken = default);

    // Locks every admin row so two admin changes can't both pass the last-admin check.
    Task LockAdminsAsync(CancellationToken cancellationToken = default);
}
