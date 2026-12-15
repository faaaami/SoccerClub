namespace backend.Application.DTOs.Admin;

public record AdminDashboardResponse(
    DateOnly From,
    DateOnly To,
    DashboardTotals Totals,
    IReadOnlyList<DailyPoint> Daily,
    IReadOnlyList<GroundUtilisation> Utilisation,
    IReadOnlyList<UpcomingBooking> Upcoming
);

public record DashboardTotals(
    int ConfirmedBookings,
    int CancelledBookings,
    decimal Revenue,
    int ActiveGrounds,
    int VerifiedUsers,
    int NewRegistrations
);

public record DailyPoint(DateOnly Date, int Confirmed, int Cancelled, decimal Revenue);

public record GroundUtilisation(
    Guid GroundId,
    string GroundName,
    decimal BookedHours,
    decimal OpenHours,
    decimal UtilisationPercent
);

public record UpcomingBooking(
    Guid Id,
    string GroundName,
    string UserName,
    string UserEmail,
    DateOnly Date,
    TimeOnly Start,
    TimeOnly End,
    decimal Price
);