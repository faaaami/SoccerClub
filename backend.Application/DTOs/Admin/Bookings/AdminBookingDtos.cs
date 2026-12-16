namespace backend.Application.DTOs.Admin.Bookings;

// Date, Start and End are UAE local time.
public record AdminBookingResponse(
    Guid Id,
    Guid GroundId,
    string GroundName,
    Guid UserId,
    string CustomerName,
    string CustomerEmail,
    string? CustomerPhone,
    DateOnly Date,
    TimeOnly Start,
    TimeOnly End,
    int DurationMinutes,
    decimal Price,
    string Status,
    DateTime? CancelledAtUtc,
    bool CanChange
);

// The new start time for an existing booking. The duration and ground stay the same.
public record RescheduleBookingRequest(DateOnly Date, TimeOnly StartTime);
