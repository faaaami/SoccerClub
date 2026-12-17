using backend.Application.Common.Paging;
using backend.Application.DTOs.Admin.Bookings;

namespace backend.Application.Interfaces.Services;

public interface IAdminBookingService
{
    // Status is "Confirmed" or "Cancelled" when given. Date is a UAE day.
    // Every matching booking. Used where the full list is needed, e.g. one user's history.
    Task<IReadOnlyList<AdminBookingResponse>> ListAsync(Guid? groundId, DateOnly? date, Guid? userId, string? status, string? search, CancellationToken cancellationToken = default);
    // One page of the same list, for the bookings table.
    Task<PagedResult<AdminBookingResponse>> ListPageAsync(Guid? groundId, DateOnly? date, Guid? userId, string? status, string? search, PageRequest page, CancellationToken cancellationToken = default);
    Task<AdminBookingResponse> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AdminBookingResponse> RescheduleAsync(Guid id, RescheduleBookingRequest request, CancellationToken cancellationToken = default);
    Task<AdminBookingResponse> CancelAsync(Guid adminUserId, Guid id, CancellationToken cancellationToken = default);
}
