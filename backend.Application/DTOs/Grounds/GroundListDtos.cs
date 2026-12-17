using backend.Domain.Enums;

namespace backend.Application.DTOs.Grounds;

// One row of the public grounds list, read straight from SQL (only the first photo, not all of them).
public record GroundSummaryRow(
    Guid Id,
    string Name,
    UaeEmirate Emirate,
    string Address,
    decimal HourlyRate,
    string? PrimaryPhotoUrl
);

// Figures for the landing page, so it doesn't have to download every ground to count them.
public record GroundStatsResponse(
    int TotalGrounds,
    decimal? LowestHourlyRate,
    IReadOnlyList<EmirateGroundCount> Emirates
);

public record EmirateGroundCount(string Emirate, int GroundCount);

// Raw numbers from the repository; the service turns them into GroundStatsResponse.
public record GroundStatsRow(int TotalGrounds, decimal? LowestHourlyRate, IReadOnlyList<(UaeEmirate Emirate, int Count)> Emirates);
