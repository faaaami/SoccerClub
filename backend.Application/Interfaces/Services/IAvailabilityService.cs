using backend.Application.DTOs.Availability;

namespace backend.Application.Interfaces.Services;

public interface IAvailabilityService
{
    Task<AvailabilityResponse> GetAvailabilityAsync(Guid groundId, DateOnly date, int durationMinutes, CancellationToken cancellationToken = default);
}
