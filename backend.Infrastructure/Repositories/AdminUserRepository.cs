using backend.Application.Common.Paging;
using backend.Application.Interfaces.Repositories;
using backend.Domain.Entities;
using backend.Domain.Enums;
using backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace backend.Infrastructure.Repositories;

public class AdminUserRepository : IAdminUserRepository
{
    private readonly AppDbContext _db;

    public AdminUserRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<PagedResult<AdminUserRow>> SearchAsync(AdminUserFilter filter, PageRequest page, CancellationToken cancellationToken = default)
    {
        var query = _db.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            query = query.Where(u => u.FullName.ToLower().Contains(term) || u.Email.Contains(term));
        }

        if (filter.Role is { } role)
        {
            query = query.Where(u => u.Role == role);
        }

        if (filter.IsEmailVerified is { } verified)
        {
            query = query.Where(u => u.IsEmailVerified == verified);
        }

        if (filter.IsActive is { } active)
        {
            query = query.Where(u => u.IsActive == active);
        }

        // The booking count is a sub-query per row, so it only runs for the rows on this page.
        return query
            .OrderBy(u => u.FullName)
            .ThenBy(u => u.Id)
            .Select(u => new AdminUserRow(u, _db.Bookings.Count(b => b.UserId == u.Id)))
            .ToPagedResultAsync(page, cancellationToken);
    }

    public async Task<AdminUserRow?> GetRowAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new AdminUserRow(u, _db.Bookings.Count(b => b.UserId == u.Id)))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> HasLinkedRecordsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var hasBookings = await _db.Bookings.AnyAsync(
            b => b.UserId == userId || b.CancelledByUserId == userId,
            cancellationToken);

        if (hasBookings)
        {
            return true;
        }

        return await _db.BlockedSlots.AnyAsync(s => s.CreatedByUserId == userId, cancellationToken);
    }

    public Task<int> CountOtherActiveAdminsAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _db.Users.CountAsync(
            u => u.Role == UserRole.Admin && u.IsActive && u.Id != userId,
            cancellationToken);

    public Task LockAdminsAsync(CancellationToken cancellationToken = default) =>
        _db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM \"Users\" WHERE \"Role\" = {UserRole.Admin.ToString()} FOR UPDATE",
            cancellationToken);
}
