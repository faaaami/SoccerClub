namespace backend.Application.Common.Scheduling;

// Converts between UAE local time (what users see) and UTC (what the database stores).
// UAE has no daylight saving time, so this zone is always UTC+4.
public static class UaeTime
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Dubai");

    public static DateTime ToUtc(DateOnly date, TimeOnly time) =>
        TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(time), Zone);

    public static DateOnly ToDate(DateTime utc) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, Zone));

    public static TimeOnly ToTime(DateTime utc) =>
        TimeOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, Zone));
}
