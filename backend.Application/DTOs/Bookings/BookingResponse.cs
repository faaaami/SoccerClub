namespace backend.Application.DTOs.Bookings;

// Date, Start, and End are UAE local time.
public record BookingResponse(
    Guid Id,
    Guid GroundId,
    string GroundName,
    DateOnly Date,
    TimeOnly Start,
    TimeOnly End,
    int DurationMinutes,
    decimal Price,
    string Status,
    bool CanCancel
);
