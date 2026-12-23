using backend.Application.Common.Exceptions;
using backend.Application.Common.Options;
using backend.Application.Common.Scheduling;
using backend.Application.DTOs.Availability;
using backend.Application.Interfaces.Repositories;
using backend.Application.Interfaces.Services;
using backend.Domain.Enums;
using Microsoft.Extensions.Options;

namespace backend.Application.Services;

public class AvailabilityService : IAvailabilityService
{
    // A new slot can start every hour.
    private const int StepMinutes = 60;

    private readonly IGroundRepository _grounds;
    private readonly IScheduleRepository _schedule;
    private readonly BookingOptions _options;

    public AvailabilityService(IGroundRepository grounds, IScheduleRepository schedule, IOptions<BookingOptions> options)
    {
        _grounds = grounds;
        _schedule = schedule;
        _options = options.Value;
    }

    public async Task<AvailabilityResponse> GetAvailabilityAsync(Guid groundId, DateOnly date, int durationMinutes, CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;
        BookingWindow.EnsureDateInRange(_options, date, nowUtc);

        var ground = await _grounds.GetActiveByIdAsync(groundId, cancellationToken)
            ?? throw new NotFoundException("Ground not found.");

        if (durationMinutes == 60 && !ground.AllowsSixtyMinutes)
        {
            throw new ValidationException("This ground does not allow 60 minute sessions.");
        }

        if (durationMinutes == 90 && !ground.AllowsNinetyMinutes)
        {
            throw new ValidationException("This ground does not allow 90 minute sessions.");
        }

        var dayStart = UaeTime.ToUtc(date, ground.OpeningTime);
        var dayEnd = UaeTime.ToUtc(date, ground.ClosingTime);

        var bookings = await _schedule.GetConfirmedBookingsAsync(groundId, dayStart, dayEnd, cancellationToken);
        var blocks = await _schedule.GetBlockedSlotsAsync(groundId, dayStart, dayEnd, cancellationToken);

        var price = Math.Round(ground.HourlyRate * durationMinutes / 60m, 2);
        var slots = new List<SlotResponse>();

        // Slots that start too soon (or have already started) can't be booked any more.
        var earliestStartUtc = BookingWindow.EarliestStartUtc(_options, nowUtc);

        for (var start = dayStart; start.AddMinutes(durationMinutes) <= dayEnd; start = start.AddMinutes(StepMinutes))
        {
            var end = start.AddMinutes(durationMinutes);

            // Only a slot that starts exactly when a booking starts is "Booked".
            // Other start times that overlap a booking (or a block), or start too soon, are unavailable.
            var status = bookings.Any(b => b.Start == start)
                ? SlotStatus.Booked
                : start < earliestStartUtc
                  || bookings.Any(b => Overlaps(b, start, end))
                  || blocks.Any(b => Overlaps(b, start, end))
                    ? SlotStatus.Blocked
                    : SlotStatus.Free;

            slots.Add(new SlotResponse(UaeTime.ToTime(start), UaeTime.ToTime(end), price, status.ToString()));
        }

        return new AvailabilityResponse(groundId, date, durationMinutes, slots);
    }

    private static bool Overlaps(TimeRange range, DateTime start, DateTime end) =>
        range.Start < end && range.End > start;
}
