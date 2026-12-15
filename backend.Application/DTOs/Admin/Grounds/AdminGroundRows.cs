using backend.Domain.Enums;

namespace backend.Application.DTOs.Admin.Grounds;

public record AdminGroundRow(
    Guid Id,
    string Name,
    string Address,
    UaeEmirate Emirate,
    decimal HourlyRate,
    bool IsActive,
    int PhotoCount,
    bool HasBookings
);

public record BlockRow(Guid Id, DateTime StartUtc, DateTime EndUtc, string? Reason);
