namespace backend.Application.DTOs.Admin.BlockedSlots;

// Date, Start, End are UAE local time. End must be after Start on the same date.
public record BlockedSlotRequest(
    Guid GroundId,
    DateOnly Date,
    TimeOnly Start,
    TimeOnly End,
    string? Reason
);

public record BlockedSlotResponse(
    Guid Id,
    Guid GroundId,
    string GroundName,
    DateOnly Date,
    TimeOnly Start,
    TimeOnly End,
    string? Reason,
    DateTime CreatedAtUtc
);