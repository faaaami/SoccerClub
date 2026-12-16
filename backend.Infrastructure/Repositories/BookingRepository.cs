using backend.Application.Common.Exceptions;
using backend.Application.Common.Scheduling;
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

    public async Task<IReadOnlyList<Booking>> GetForAdminAsync(AdminBookingFilter filter, CancellationToken cancellationToken = default)
    {
        var query = _db.Bookings
            .AsNoTracking()
            .Include(b => b.Ground)
            .Include(b => b.User)
            .AsQueryable();

        if (filter.GroundId is { } groundId)
        {
            query = query.Where(b => b.GroundId == groundId);
        }

        if (filter.FromUtc is { } from)
        {
            query = query.Where(b => b.SlotStartUtc >= from);
        }

        if (filter.ToUtc is { } to)
        {
            query = query.Where(b => b.SlotStartUtc < to);
        }

        if (filter.UserId is { } userId)
        {
            query = query.Where(b => b.UserId == userId);
        }

        if (filter.Status is { } status)
        {
            query = query.Where(b => b.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            query = query.Where(b => b.User.FullName.ToLower().Contains(term) || b.User.Email.ToLower().Contains(term));
        }

        return await query.OrderBy(b => b.SlotStartUtc).ToListAsync(cancellationToken);
    }

    public Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Bookings
            .Include(b => b.Ground)
            .Include(b => b.User)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public async Task<IReadOnlyList<TimeRange>> GetOverlappingConfirmedAsync(Guid groundId, DateTime startUtc, DateTime endUtc, Guid excludeId, CancellationToken cancellationToken = default) =>
        await _db.Bookings
            .AsNoTracking()
            .Where(b => b.GroundId == groundId
                && b.Status == BookingStatus.Confirmed
                && b.Id != excludeId
                && b.SlotStartUtc < endUtc
                && b.SlotEndUtc > startUtc)
            .Select(b => new TimeRange(b.SlotStartUtc, b.SlotEndUtc))
            .ToListAsync(cancellationToken);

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

    public async Task UpdateAsync(Booking booking, CancellationToken cancellationToken = default)
    {
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // A reschedule can land on a start time that another confirmed booking just took.
            throw new ConflictException("This slot is no longer available.");
        }
    }
}
