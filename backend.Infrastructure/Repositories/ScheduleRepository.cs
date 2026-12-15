using backend.Application.Common.Scheduling;
using backend.Application.Interfaces.Repositories;
using backend.Domain.Enums;
using backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace backend.Infrastructure.Repositories;

public class ScheduleRepository : IScheduleRepository
{
    private readonly AppDbContext _db;

    public ScheduleRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<TimeRange>> GetConfirmedBookingsAsync(Guid groundId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
        await _db.Bookings
            .AsNoTracking()
            .Where(b => b.GroundId == groundId
                && b.Status == BookingStatus.Confirmed
                && b.SlotStartUtc < toUtc
                && b.SlotEndUtc > fromUtc)
            .Select(b => new TimeRange(b.SlotStartUtc, b.SlotEndUtc))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TimeRange>> GetBlockedSlotsAsync(Guid groundId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
        await _db.BlockedSlots
            .AsNoTracking()
            .Where(s => s.GroundId == groundId
                && s.StartUtc < toUtc
                && s.EndUtc > fromUtc)
            .Select(s => new TimeRange(s.StartUtc, s.EndUtc))
            .ToListAsync(cancellationToken);
}
