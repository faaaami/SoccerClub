using backend.Application.DTOs.Bookings;

namespace backend.Application.Interfaces.Services;

public interface IBookingService
{
    Task<BookingResponse> CreateAsync(Guid userId, CreateBookingRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookingResponse>> GetMineAsync(Guid userId, string scope, CancellationToken cancellationToken = default);
    Task<BookingResponse> CancelAsync(Guid userId, Guid bookingId, CancellationToken cancellationToken = default);
}
