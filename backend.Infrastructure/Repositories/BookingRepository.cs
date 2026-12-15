using backend.Application.Common.Exceptions;
using backend.Application.Interfaces.Repositories;
using backend.Domain.Entities;
using backend.Domain.Enums;
using backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace backend.Infrastructure.Repositories;

public class BookingRepository : IBookingRepository
{
    private readonly AppDbContext _db;

    public BookingRepository(AppDbContext db)
    {
        _db = db;
    }

    // FOR UPDATE makes other transactions wait on this row until ours commits or rolls back.
    public Task LockUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM \"Users\" WHERE \"Id\" = {userId} FOR UPDATE", cancellationToken);

    public Task LockGroundAsync(Guid groundId, CancellationToken cancellationToken = default) =>
        _db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM \"Grounds\" WHERE \"Id\" = {groundId} FOR UPDATE", cancellationToken);

    public Task<int> CountUpcomingConfirmedAsync(Guid userId, DateTime nowUtc, CancellationToken cancellationToken = default) =>
        _db.Bookings.CountAsync(b =>
            b.UserId == userId
            && b.Status == BookingStatus.Confirmed
            && b.SlotEndUtc > nowUtc,
            cancellationToken);

    public async Task<IReadOnlyList<Booking>> GetForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await _db.Bookings
            .AsNoTracking()
            .Include(b => b.Ground)
            .Where(b => b.UserId == userId)
            .ToListAsync(cancellationToken);

    public Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Bookings
            .Include(b => b.Ground)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public async Task AddAsync(Booking booking, CancellationToken cancellationToken = default)
    {
        _db.Bookings.Add(booking);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("This slot is no longer available.");
        }
    }

    public Task UpdateAsync(Booking booking, CancellationToken cancellationToken = default) =>
        _db.SaveChangesAsync(cancellationToken);
}
