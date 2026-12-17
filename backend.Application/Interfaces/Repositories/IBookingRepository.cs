using backend.Application.Common.Paging;
using backend.Application.Common.Scheduling;
using backend.Domain.Entities;
using backend.Domain.Enums;

namespace backend.Application.Interfaces.Repositories;

// Filters for the admin bookings list. Null means "don't filter on this".
public record AdminBookingFilter(
    Guid? GroundId,
    DateTime? FromUtc,
    DateTime? ToUtc,
    Guid? UserId,
    BookingStatus? Status,
    string? Search);

public interface IBookingRepository
{
    // Row locks, held until the surrounding transaction ends. Call them inside ITransactionRunner.ExecuteAsync.
    Task LockUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task LockGroundAsync(Guid groundId, CancellationToken cancellationToken = default);

    Task<int> CountUpcomingConfirmedAsync(Guid userId, DateTime nowUtc, CancellationToken cancellationToken = default);
    // Upcoming = confirmed and not finished yet (soonest first). Past = everything else (most recent first).
    // Includes the ground.
    Task<PagedResult<Booking>> GetForUserPageAsync(Guid userId, bool upcoming, DateTime nowUtc, PageRequest page, CancellationToken cancellationToken = default);
    // Every matching booking, in time order. Includes the ground and the customer.
    Task<IReadOnlyList<Booking>> GetForAdminAsync(AdminBookingFilter filter, CancellationToken cancellationToken = default);
    // One page of the same list.
    Task<PagedResult<Booking>> GetForAdminPageAsync(AdminBookingFilter filter, PageRequest page, CancellationToken cancellationToken = default);
    // Includes the ground and the customer.
    Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    // Confirmed bookings on the ground that overlap the range, ignoring the booking with excludeId.
    Task<IReadOnlyList<TimeRange>> GetOverlappingConfirmedAsync(Guid groundId, DateTime startUtc, DateTime endUtc, Guid excludeId, CancellationToken cancellationToken = default);

    // Throws ConflictException if the database rejects a duplicate confirmed start time (a race that got past the checks).
    Task AddAsync(Booking booking, CancellationToken cancellationToken = default);
    Task UpdateAsync(Booking booking, CancellationToken cancellationToken = default);
}
