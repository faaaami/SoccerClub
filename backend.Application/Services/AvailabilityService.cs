using backend.Application.Common.Exceptions;
using backend.Application.Common.Scheduling;
using backend.Application.DTOs.Availability;
using backend.Application.Interfaces.Repositories;
using backend.Application.Interfaces.Services;
using backend.Domain.Enums;

namespace backend.Application.Services;

public class AvailabilityService : IAvailabilityService
{
    // UAE has no daylight saving time, so this zone is always UTC+4.
    private static readonly TimeZoneInfo UaeTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Dubai");

    // A new slot can start every 30 minutes.
    private const int StepMinutes = 30;

    private readonly IGroundRepository _grounds;
    private readonly IScheduleRepository _schedule;

    public AvailabilityService(IGroundRepository grounds, IScheduleRepository schedule)
    {
        _grounds = grounds;
        _schedule = schedule;
    }

    public async Task<AvailabilityResponse> GetAvailabilityAsync(Guid groundId, DateOnly date, int durationMinutes, CancellationToken cancellationToken = default)
    {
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

        var dayStart = ToUtc(date, ground.OpeningTime);
        var dayEnd = ToUtc(date, ground.ClosingTime);

        var bookings = await _schedule.GetConfirmedBookingsAsync(groundId, dayStart, dayEnd, cancellationToken);
        var blocks = await _schedule.GetBlockedSlotsAsync(groundId, dayStart, dayEnd, cancellationToken);

        var price = Math.Round(ground.HourlyRate * durationMinutes / 60m, 2);
        var slots = new List<SlotResponse>();

        for (var start = dayStart; start.AddMinutes(durationMinutes) <= dayEnd; start = start.AddMinutes(StepMinutes))
        {
            var end = start.AddMinutes(durationMinutes);

            var status = bookings.Any(b => Overlaps(b, start, end))
                ? SlotStatus.Booked
                : blocks.Any(b => Overlaps(b, start, end))
                    ? SlotStatus.Blocked
                    : SlotStatus.Free;

            slots.Add(new SlotResponse(ToLocalTime(start), ToLocalTime(end), price, status.ToString()));
        }

        return new AvailabilityResponse(groundId, date, durationMinutes, slots);
    }

    private static bool Overlaps(TimeRange range, DateTime start, DateTime end) =>
        range.Start < end && range.End > start;

    private static DateTime ToUtc(DateOnly date, TimeOnly time) =>
        TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(time), UaeTimeZone);

    private static TimeOnly ToLocalTime(DateTime utc) =>
        TimeOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, UaeTimeZone));
}
