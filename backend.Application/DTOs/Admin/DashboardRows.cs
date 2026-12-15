using backend.Domain.Enums;

namespace backend.Application.DTOs.Admin;

public record BookingRow(Guid GroundId, BookingStatus Status, int DurationMinutes, decimal Price, DateTime SlotStartUtc);

public record GroundHours(Guid Id, string Name, TimeOnly Opening, TimeOnly Closing);

public record UpcomingRow(
    Guid Id,
    string GroundName,
    string UserName,
    string UserEmail,
    DateTime SlotStartUtc,
    DateTime SlotEndUtc,
    decimal Price
);