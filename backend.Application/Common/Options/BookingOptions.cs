namespace backend.Application.Common.Options;

// Business rules for customer bookings. Each one can be changed in the "Booking" section of
// appsettings.json (or with environment variables such as Booking__MaxDaysAhead) without a code change.
// Admins are not bound by these rules when they move a booking.
public class BookingOptions
{
    public const string SectionName = "Booking";

    // The furthest ahead a customer can book, in days from today (UAE time).
    public int MaxDaysAhead { get; set; } = 30;

    // How long before the start time a slot stops being bookable.
    public int MinLeadTimeMinutes { get; set; } = 60;

    // Customers can cancel only until this many hours before the start time.
    public int CancellationCutoffHours { get; set; } = 24;

    public bool IsValid() =>
        MaxDaysAhead >= 1 && MinLeadTimeMinutes >= 0 && CancellationCutoffHours >= 0;
}
