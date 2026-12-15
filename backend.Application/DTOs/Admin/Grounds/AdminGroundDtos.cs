namespace backend.Application.DTOs.Admin.Grounds;

// Body for create and update. Emirate is a string such as "Dubai". Times are UAE local, e.g. "09:00:00".
public record GroundDetailsRequest(
    string Name,
    string? Description,
    string Address,
    string Emirate,
    decimal HourlyRate,
    bool AllowsSixtyMinutes,
    bool AllowsNinetyMinutes,
    TimeOnly OpeningTime,
    TimeOnly ClosingTime
);

public record SetGroundStatusRequest(bool? IsActive);

public record GroundPhotoRequest(string ImageUrl, int SortOrder);

public record AdminGroundSummary(
    Guid Id,
    string Name,
    string Address,
    string Emirate,
    decimal HourlyRate,
    bool IsActive,
    int PhotoCount,
    bool HasBookings
);

public record AdminGroundPhoto(Guid Id, string ImageUrl, int SortOrder);

// Date, Start, and End are UAE local time.
public record AdminGroundBlock(Guid Id, DateOnly Date, TimeOnly Start, TimeOnly End, string? Reason);

public record AdminGroundDetail(
    Guid Id,
    string Name,
    string? Description,
    string Address,
    string Emirate,
    decimal HourlyRate,
    bool AllowsSixtyMinutes,
    bool AllowsNinetyMinutes,
    TimeOnly OpeningTime,
    TimeOnly ClosingTime,
    bool IsActive,
    bool HasBookings,
    IReadOnlyList<AdminGroundPhoto> Photos,
    IReadOnlyList<AdminGroundBlock> Blocks
);
