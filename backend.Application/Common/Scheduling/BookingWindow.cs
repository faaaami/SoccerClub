using backend.Application.Common.Exceptions;
using backend.Application.Common.Options;

namespace backend.Application.Common.Scheduling;

// The range of dates and times a customer can book: not too far ahead, and not too close to the start.
// Booking and availability both use it, so the slots shown as free are exactly the ones that can be booked.
public static class BookingWindow
{
    // The last date a customer can book, counted from today in UAE time.
    public static DateOnly LastBookableDate(BookingOptions options, DateTime nowUtc) =>
        UaeTime.ToDate(nowUtc).AddDays(options.MaxDaysAhead);

    // The earliest start time that is still bookable.
    public static DateTime EarliestStartUtc(BookingOptions options, DateTime nowUtc) =>
        nowUtc.AddMinutes(options.MinLeadTimeMinutes);

    public static void EnsureDateInRange(BookingOptions options, DateOnly date, DateTime nowUtc)
    {
        if (date > LastBookableDate(options, nowUtc))
        {
            throw new ValidationException($"You can book at most {options.MaxDaysAhead} days ahead.");
        }
    }

    public static void EnsureBookable(BookingOptions options, DateOnly date, DateTime startUtc, DateTime nowUtc)
    {
        if (startUtc <= nowUtc)
        {
            throw new ValidationException("This time has already passed.");
        }

        if (startUtc < EarliestStartUtc(options, nowUtc))
        {
            throw new ValidationException(
                $"Bookings must be made at least {Describe(options.MinLeadTimeMinutes)} before the start time.");
        }

        EnsureDateInRange(options, date, nowUtc);
    }

    // 60 -> "1 hour", 120 -> "2 hours", 45 -> "45 minutes".
    private static string Describe(int minutes) =>
        minutes % 60 == 0
            ? $"{minutes / 60} hour{(minutes == 60 ? "" : "s")}"
            : $"{minutes} minutes";
}
