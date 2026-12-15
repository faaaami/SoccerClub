using backend.Application.DTOs.Admin;
using backend.Application.Interfaces.Repositories;
using backend.Domain.Enums;
using backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace backend.Infrastructure.Repositories;

public class AdminDashboardRepository : IAdminDashboardRepository
{
    private readonly AppDbContext _db;

    public AdminDashboardRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<BookingRow>> GetBookingsStartingBetweenAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
        await _db.Bookings
            .AsNoTracking()
            .Where(b => b.SlotStartUtc >= fromUtc && b.SlotStartUtc < toUtc)
            .Select(b => new BookingRow(b.GroundId, b.Status, b.DurationMinutes, b.Price, b.SlotStartUtc))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<GroundHours>> GetActiveGroundsAsync(CancellationToken cancellationToken = default) =>
        await _db.Grounds
            .AsNoTracking()
            .Where(g => g.IsActive)
            .OrderBy(g => g.Name)
            .Select(g => new GroundHours(g.Id, g.Name, g.OpeningTime, g.ClosingTime))
            .ToListAsync(cancellationToken);

    public Task<int> CountVerifiedUsersAsync(CancellationToken cancellationToken = default) =>
        _db.Users.CountAsync(u => u.IsEmailVerified, cancellationToken);

    public Task<int> CountRegistrationsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
        _db.Users.CountAsync(u => u.CreatedAtUtc >= fromUtc && u.CreatedAtUtc < toUtc, cancellationToken);

    public async Task<IReadOnlyList<UpcomingRow>> GetUpcomingConfirmedAsync(DateTime nowUtc, int take, CancellationToken cancellationToken = default) =>
        await _db.Bookings
            .AsNoTracking()
            .Where(b => b.Status == BookingStatus.Confirmed && b.SlotStartUtc >= nowUtc)
            .OrderBy(b => b.SlotStartUtc)
            .Take(take)
            .Select(b => new UpcomingRow(
                b.Id,
                b.Ground.Name,
                b.User.FullName,
                b.User.Email,
                b.SlotStartUtc,
                b.SlotEndUtc,
                b.Price))
            .ToListAsync(cancellationToken);
}