using backend.Application.Common.Scheduling;
using backend.Domain.Entities;

namespace backend.Application.Interfaces.Repositories;

public interface IAdminBlockedSlotRepository
{
    Task<IReadOnlyList<BlockedSlot>> GetForDayAsync(Guid? groundId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
    Task<BlockedSlot?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    // Fresh copy from the database, for building responses after a save.
    Task<BlockedSlot?> GetReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> GroundExistsAsync(Guid groundId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TimeRange>> GetOverlappingBlocksAsync(Guid groundId, DateTime startUtc, DateTime endUtc, Guid? excludeId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TimeRange>> GetOverlappingBookingsAsync(Guid groundId, DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken = default);
    Task AddAsync(BlockedSlot slot, CancellationToken cancellationToken = default);
    Task UpdateAsync(BlockedSlot slot, CancellationToken cancellationToken = default);
    Task DeleteAsync(BlockedSlot slot, CancellationToken cancellationToken = default);
}