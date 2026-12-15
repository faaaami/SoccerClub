using backend.Domain.Entities;

namespace backend.Application.Interfaces.Repositories;

public interface IBookingRepository
{
    // Row locks, held until the surrounding transaction ends. Call them inside ITransactionRunner.ExecuteAsync.
    Task LockUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task LockGroundAsync(Guid groundId, CancellationToken cancellationToken = default);

    Task<int> CountUpcomingConfirmedAsync(Guid userId, DateTime nowUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Booking>> GetForUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    // Throws ConflictException if the database rejects a duplicate confirmed start time (a race that got past the checks).
    Task AddAsync(Booking booking, CancellationToken cancellationToken = default);
    Task UpdateAsync(Booking booking, CancellationToken cancellationToken = default);
}
