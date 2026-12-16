using backend.Application.DTOs.Admin.Bookings;

namespace backend.Application.Interfaces.Services;

public interface IAdminBookingService
{
    // Status is "Confirmed" or "Cancelled" when given. Date is a UAE day.
    Task<IReadOnlyList<AdminBookingResponse>> ListAsync(Guid? groundId, DateOnly? date, Guid? userId, string? status, string? search, CancellationToken cancellationToken = default);
    Task<AdminBookingResponse> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AdminBookingResponse> RescheduleAsync(Guid id, RescheduleBookingRequest request, CancellationToken cancellationToken = default);
    Task<AdminBookingResponse> CancelAsync(Guid adminUserId, Guid id, CancellationToken cancellationToken = default);
}
