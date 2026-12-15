using backend.Application.DTOs.Admin;

namespace backend.Application.Interfaces.Repositories;

public interface IAdminDashboardRepository
{
    Task<IReadOnlyList<BookingRow>> GetBookingsStartingBetweenAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GroundHours>> GetActiveGroundsAsync(CancellationToken cancellationToken = default);
    Task<int> CountVerifiedUsersAsync(CancellationToken cancellationToken = default);
    Task<int> CountRegistrationsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UpcomingRow>> GetUpcomingConfirmedAsync(DateTime nowUtc, int take, CancellationToken cancellationToken = default);
}