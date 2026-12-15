namespace backend.Application.DTOs.Bookings;

// Date and StartTime are UAE local time, e.g. "2026-12-20" and "09:30".
public record CreateBookingRequest(Guid GroundId, DateOnly Date, TimeOnly StartTime, int DurationMinutes);
