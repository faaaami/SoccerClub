using backend.Application.Common.Scheduling;
using backend.Application.Interfaces.Repositories;
using backend.Domain.Entities;
using backend.Domain.Enums;
using backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace backend.Infrastructure.Repositories;

public class AdminBlockedSlotRepository : IAdminBlockedSlotRepository
{
    private readonly AppDbContext _db;

    public AdminBlockedSlotRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<BlockedSlot>> GetForDayAsync(Guid? groundId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        IQueryable<BlockedSlot> query = _db.BlockedSlots
            .AsNoTracking()
            .Include(s => s.Ground)
            .Where(s => s.StartUtc < toUtc && s.EndUtc > fromUtc);

        if (groundId is not null)
        {
            query = query.Where(s => s.GroundId == groundId.Value);
        }

        return await query.OrderBy(s => s.GroundId).ThenBy(s => s.StartUtc).ToListAsync(cancellationToken);
    }

    public Task<BlockedSlot?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.BlockedSlots.Include(s => s.Ground).FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<BlockedSlot?> GetReadOnlyAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.BlockedSlots.AsNoTracking().Include(s => s.Ground).FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<bool> GroundExistsAsync(Guid groundId, CancellationToken cancellationToken = default) =>
        _db.Grounds.AnyAsync(g => g.Id == groundId, cancellationToken);

    public async Task<IReadOnlyList<TimeRange>> GetOverlappingBlocksAsync(Guid groundId, DateTime startUtc, DateTime endUtc, Guid? excludeId, CancellationToken cancellationToken = default)
    {
        var query = _db.BlockedSlots
            .AsNoTracking()
            .Where(s => s.GroundId == groundId && s.StartUtc < endUtc && s.EndUtc > startUtc);

        if (excludeId is not null)
        {
            query = query.Where(s => s.Id != excludeId.Value);
        }

        return await query.Select(s => new TimeRange(s.StartUtc, s.EndUtc)).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TimeRange>> GetOverlappingBookingsAsync(Guid groundId, DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken = default) =>
        await _db.Bookings
            .AsNoTracking()
            .Where(b => b.GroundId == groundId
                && b.Status == BookingStatus.Confirmed
                && b.SlotStartUtc < endUtc
                && b.SlotEndUtc > startUtc)
            .Select(b => new TimeRange(b.SlotStartUtc, b.SlotEndUtc))
            .ToListAsync(cancellationToken);

    public async Task AddAsync(BlockedSlot slot, CancellationToken cancellationToken = default)
    {
        _db.BlockedSlots.Add(slot);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task UpdateAsync(BlockedSlot slot, CancellationToken cancellationToken = default) =>
        _db.SaveChangesAsync(cancellationToken);

    public async Task DeleteAsync(BlockedSlot slot, CancellationToken cancellationToken = default)
    {
        _db.BlockedSlots.Remove(slot);
        await _db.SaveChangesAsync(cancellationToken);
    }
}