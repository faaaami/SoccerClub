using backend.Application.Common.Scheduling;

namespace backend.Application.Interfaces.Repositories;

public interface IScheduleRepository
{
    Task<IReadOnlyList<TimeRange>> GetConfirmedBookingsAsync(Guid groundId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TimeRange>> GetBlockedSlotsAsync(Guid groundId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
}
