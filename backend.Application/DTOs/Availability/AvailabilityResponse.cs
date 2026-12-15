namespace backend.Application.DTOs.Availability;

public record AvailabilityResponse(
    Guid GroundId,
    DateOnly Date,
    int DurationMinutes,
    IReadOnlyList<SlotResponse> Slots
);
