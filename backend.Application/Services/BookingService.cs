using backend.Application.Common.Exceptions;
using backend.Application.Common.Scheduling;
using backend.Application.DTOs.Bookings;
using backend.Application.Interfaces.Repositories;
using backend.Application.Interfaces.Services;
using backend.Domain.Entities;
using backend.Domain.Enums;

namespace backend.Application.Services;

public class BookingService : IBookingService
{
    private const int MaxUpcomingBookingsPerUser = 2;
    private const int SlotStepMinutes = 30;

    private readonly IGroundRepository _grounds;
    private readonly IScheduleRepository _schedule;
    private readonly IBookingRepository _bookings;
    private readonly ITransactionRunner _transactions;

    public BookingService(
        IGroundRepository grounds,
        IScheduleRepository schedule,
        IBookingRepository bookings,
        ITransactionRunner transactions)
    {
        _grounds = grounds;
        _schedule = schedule;
        _bookings = bookings;
        _transactions = transactions;
    }

    public async Task<BookingResponse> CreateAsync(Guid userId, CreateBookingRequest request, CancellationToken cancellationToken = default)
    {
        if (request.DurationMinutes != 60 && request.DurationMinutes != 90)
        {
            throw new ValidationException("Duration must be 60 or 90 minutes.");
        }

        if (request.StartTime.Minute % SlotStepMinutes != 0 || request.StartTime.Second != 0)
        {
            throw new ValidationException("Start time must be on the hour or half hour.");
        }

        var ground = await _grounds.GetActiveByIdAsync(request.GroundId, cancellationToken)
            ?? throw new NotFoundException("Ground not found.");

        if (request.DurationMinutes == 60 && !ground.AllowsSixtyMinutes)
        {
            throw new ValidationException("This ground does not allow 60 minute sessions.");
        }

        if (request.DurationMinutes == 90 && !ground.AllowsNinetyMinutes)
        {
            throw new ValidationException("This ground does not allow 90 minute sessions.");
        }

        var nowUtc = DateTime.UtcNow;
        var startUtc = UaeTime.ToUtc(request.Date, request.StartTime);
        var endUtc = startUtc.AddMinutes(request.DurationMinutes);

        if (startUtc <= nowUtc)
        {
            throw new ValidationException("This time has already passed.");
        }

        var openUtc = UaeTime.ToUtc(request.Date, ground.OpeningTime);
        var closeUtc = UaeTime.ToUtc(request.Date, ground.ClosingTime);

        if (startUtc < openUtc || endUtc > closeUtc)
        {
            throw new ValidationException("This time is outside the ground's opening hours.");
        }

        var price = Math.Round(ground.HourlyRate * request.DurationMinutes / 60m, 2);

        var booking = new Booking
        {
            UserId = userId,
            GroundId = ground.Id,
            SlotStartUtc = startUtc,
            SlotEndUtc = endUtc,
            DurationMinutes = request.DurationMinutes,
            Price = price,
            Status = BookingStatus.Confirmed,
            CreatedAtUtc = nowUtc
        };

        return await _transactions.ExecuteAsync(async () =>
        {
            // Lock order is always user, then ground, so concurrent requests can't deadlock.
            await _bookings.LockUserAsync(userId, cancellationToken);
            await _bookings.LockGroundAsync(ground.Id, cancellationToken);

            var upcoming = await _bookings.CountUpcomingConfirmedAsync(userId, nowUtc, cancellationToken);
            if (upcoming >= MaxUpcomingBookingsPerUser)
            {
                throw new ConflictException(
                    $"You can have at most {MaxUpcomingBookingsPerUser} upcoming bookings. Cancel one before booking another.");
            }

            var confirmed = await _schedule.GetConfirmedBookingsAsync(ground.Id, startUtc, endUtc, cancellationToken);
            var blocks = await _schedule.GetBlockedSlotsAsync(ground.Id, startUtc, endUtc, cancellationToken);

            if (confirmed.Any(r => r.Start < endUtc && r.End > startUtc) ||
                blocks.Any(r => r.Start < endUtc && r.End > startUtc))
            {
                throw new ConflictException("This slot is no longer available.");
            }

            await _bookings.AddAsync(booking, cancellationToken);

            return ToResponse(booking, ground.Name);
        }, cancellationToken);
    }

    public async Task<IReadOnlyList<BookingResponse>> GetMineAsync(Guid userId, string scope, CancellationToken cancellationToken = default)
    {
        var upcomingScope = scope switch
        {
            "upcoming" => true,
            "past" => false,
            _ => throw new ValidationException("Scope must be upcoming or past.")
        };

        var nowUtc = DateTime.UtcNow;
        var all = await _bookings.GetForUserAsync(userId, cancellationToken);

        var filtered = all.Where(b => IsUpcoming(b, nowUtc) == upcomingScope);

        // Upcoming shows the soonest first; past shows the most recent first.
        var ordered = upcomingScope
            ? filtered.OrderBy(b => b.SlotStartUtc)
            : filtered.OrderByDescending(b => b.SlotStartUtc);

        return ordered.Select(b => ToResponse(b, b.Ground.Name, nowUtc)).ToList();
    }

    public async Task<BookingResponse> CancelAsync(Guid userId, Guid bookingId, CancellationToken cancellationToken = default)
    {
        var booking = await _bookings.GetByIdAsync(bookingId, cancellationToken);

        // Another user's booking returns "not found", so IDs can't be used to discover other people's bookings.
        if (booking is null || booking.UserId != userId)
        {
            throw new NotFoundException("Booking not found.");
        }

        if (booking.Status != BookingStatus.Confirmed)
        {
            throw new ConflictException("This booking is already cancelled.");
        }

        var nowUtc = DateTime.UtcNow;

        if (booking.SlotStartUtc <= nowUtc)
        {
            throw new ConflictException("This booking has already started and can't be cancelled.");
        }

        booking.Status = BookingStatus.Cancelled;
        booking.CancelledAtUtc = nowUtc;
        booking.CancelledByUserId = userId;

        await _bookings.UpdateAsync(booking, cancellationToken);

        return ToResponse(booking, booking.Ground.Name, nowUtc);
    }

    // A confirmed booking is upcoming until it ends. Cancelled bookings are always past.
    private static bool IsUpcoming(Booking booking, DateTime nowUtc) =>
        booking.Status == BookingStatus.Confirmed && booking.SlotEndUtc > nowUtc;

    private static BookingResponse ToResponse(Booking booking, string groundName, DateTime? nowUtc = null)
    {
        var now = nowUtc ?? DateTime.UtcNow;

        return new BookingResponse(
            booking.Id,
            booking.GroundId,
            groundName,
            UaeTime.ToDate(booking.SlotStartUtc),
            UaeTime.ToTime(booking.SlotStartUtc),
            UaeTime.ToTime(booking.SlotEndUtc),
            booking.DurationMinutes,
            booking.Price,
            booking.Status.ToString(),
            booking.Status == BookingStatus.Confirmed && booking.SlotStartUtc > now);
    }
}
