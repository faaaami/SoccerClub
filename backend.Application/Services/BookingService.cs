using backend.Application.Common.Exceptions;
using backend.Application.Common.Options;
using backend.Application.Common.Paging;
using backend.Application.Common.Scheduling;
using backend.Application.DTOs.Bookings;
using backend.Application.Interfaces.Repositories;
using backend.Application.Interfaces.Services;
using backend.Domain.Entities;
using backend.Domain.Enums;
using Microsoft.Extensions.Options;

namespace backend.Application.Services;

public class BookingService : IBookingService
{
    private const int MaxUpcomingBookingsPerUser = 2;
    private const int SlotStepMinutes = 60;

    private readonly IGroundRepository _grounds;
    private readonly IScheduleRepository _schedule;
    private readonly IBookingRepository _bookings;
    private readonly ITransactionRunner _transactions;
    private readonly BookingOptions _options;

    public BookingService(
        IGroundRepository grounds,
        IScheduleRepository schedule,
        IBookingRepository bookings,
        ITransactionRunner transactions,
        IOptions<BookingOptions> options)
    {
        _grounds = grounds;
        _schedule = schedule;
        _bookings = bookings;
        _transactions = transactions;
        _options = options.Value;
    }

    public async Task<BookingResponse> CreateAsync(Guid userId, CreateBookingRequest request, CancellationToken cancellationToken = default)
    {
        if (request.DurationMinutes != 60 && request.DurationMinutes != 90)
        {
            throw new ValidationException("Duration must be 60 or 90 minutes.");
        }

        if (request.StartTime.Minute % SlotStepMinutes != 0 || request.StartTime.Second != 0)
        {
            throw new ValidationException("Start time must be on the hour.");
        }

        var nowUtc = DateTime.UtcNow;
        var startUtc = UaeTime.ToUtc(request.Date, request.StartTime);
        var endUtc = startUtc.AddMinutes(request.DurationMinutes);

        BookingWindow.EnsureBookable(_options, request.Date, startUtc, nowUtc);

        return await _transactions.ExecuteAsync(async () =>
        {
            // Lock order is always user, then ground, so concurrent requests can't deadlock.
            await _bookings.LockUserAsync(userId, cancellationToken);
            await _bookings.LockGroundAsync(request.GroundId, cancellationToken);

            // Read the ground after locking it, so an admin can't change its hours or deactivate it
            // between this check and the save.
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

            var openUtc = UaeTime.ToUtc(request.Date, ground.OpeningTime);
            var closeUtc = UaeTime.ToUtc(request.Date, ground.ClosingTime);

            if (startUtc < openUtc || endUtc > closeUtc)
            {
                throw new ValidationException("This time is outside the ground's opening hours.");
            }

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

            var booking = new Booking
            {
                UserId = userId,
                GroundId = ground.Id,
                SlotStartUtc = startUtc,
                SlotEndUtc = endUtc,
                DurationMinutes = request.DurationMinutes,
                Price = Math.Round(ground.HourlyRate * request.DurationMinutes / 60m, 2),
                Status = BookingStatus.Confirmed,
                CreatedAtUtc = nowUtc
            };

            await _bookings.AddAsync(booking, cancellationToken);

            return ToResponse(booking, ground.Name, nowUtc);
        }, cancellationToken);
    }

    public async Task<PagedResult<BookingResponse>> GetMineAsync(Guid userId, string scope, PageRequest page, CancellationToken cancellationToken = default)
    {
        var upcomingScope = scope switch
        {
            "upcoming" => true,
            "past" => false,
            _ => throw new ValidationException("Scope must be upcoming or past.")
        };

        var nowUtc = DateTime.UtcNow;
        var bookings = await _bookings.GetForUserPageAsync(userId, upcomingScope, nowUtc, page, cancellationToken);

        return bookings.Map(b => ToResponse(b, b.Ground.Name, nowUtc));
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

        if (!IsBeforeCancellationCutoff(booking, nowUtc))
        {
            throw new ConflictException(
                $"Bookings can only be cancelled up to {_options.CancellationCutoffHours} hours before the start time. Please contact the venue.");
        }

        booking.Status = BookingStatus.Cancelled;
        booking.CancelledAtUtc = nowUtc;
        booking.CancelledByUserId = userId;

        await _bookings.UpdateAsync(booking, cancellationToken);

        return ToResponse(booking, booking.Ground.Name, nowUtc);
    }

    // Customers can cancel a confirmed booking only while the cutoff is still ahead of them.
    private bool IsBeforeCancellationCutoff(Booking booking, DateTime nowUtc) =>
        booking.SlotStartUtc >= nowUtc.AddHours(_options.CancellationCutoffHours);

    private BookingResponse ToResponse(Booking booking, string groundName, DateTime nowUtc) =>
        new(
            booking.Id,
            booking.GroundId,
            groundName,
            UaeTime.ToDate(booking.SlotStartUtc),
            UaeTime.ToTime(booking.SlotStartUtc),
            UaeTime.ToTime(booking.SlotEndUtc),
            booking.DurationMinutes,
            booking.Price,
            booking.Status.ToString(),
            booking.Status == BookingStatus.Confirmed
                && booking.SlotStartUtc > nowUtc
                && IsBeforeCancellationCutoff(booking, nowUtc));
}
