using backend.Application.Common.Paging;
using backend.Application.DTOs.Bookings;

namespace backend.Application.Interfaces.Services;

public interface IBookingService
{
    Task<BookingResponse> CreateAsync(Guid userId, CreateBookingRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<BookingResponse>> GetMineAsync(Guid userId, string scope, PageRequest page, CancellationToken cancellationToken = default);
    Task<BookingResponse> CancelAsync(Guid userId, Guid bookingId, CancellationToken cancellationToken = default);
}
