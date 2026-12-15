namespace backend.Application.DTOs.Grounds;

public record GroundSummaryResponse(
    Guid Id,
    string Name,
    string Emirate,
    string Address,
    decimal HourlyRate,
    string? PrimaryPhotoUrl
);