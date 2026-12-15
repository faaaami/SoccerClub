namespace backend.Application.DTOs.Grounds;

public record GroundDetailResponse(
    Guid Id,
    string Name,
    string? Description,
    string Address,
    string Emirate,
    decimal HourlyRate,
    bool AllowsSixtyMinutes,
    bool AllowsNinetyMinutes,
    decimal Price60,
    decimal? Price90,
    TimeOnly OpeningTime,
    TimeOnly ClosingTime,
    IReadOnlyList<GroundPhotoResponse> Photos
);