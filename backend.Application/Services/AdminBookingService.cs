using backend.Application.Common.Exceptions;
using backend.Application.Common.Paging;
using backend.Application.Common.Scheduling;
using backend.Application.DTOs.Admin.Bookings;
using backend.Application.Interfaces.Repositories;
using backend.Application.Interfaces.Services;
using backend.Domain.Entities;
using backend.Domain.Enums;

namespace backend.Application.Services;

public class AdminBookingService : IAdminBookingService
{
    private const int SlotStepMinutes = 60;

    private readonly IBookingRepository _bookings;
    private readonly IAdminBlockedSlotRepository _blocks;
    private readonly ITransactionRunner _transactions;

    public AdminBookingService(IBookingRepository bookings, IAdminBlockedSlotRepository blocks, ITransactionRunner transactions)
    {
        _bookings = bookings;
        _blocks = blocks;
        _transactions = transactions;
    }

    public async Task<IReadOnlyList<AdminBookingResponse>> ListAsync(Guid? groundId, DateOnly? date, Guid? userId, string? status, string? search, CancellationToken cancellationToken = default)
    {
        var filter = BuildFilter(groundId, date, userId, status, search);
        var rows = await _bookings.GetForAdminAsync(filter, cancellationToken);

        var nowUtc = DateTime.UtcNow;
        return rows.Select(b => ToResponse(b, nowUtc)).ToList();
    }

    public async Task<PagedResult<AdminBookingResponse>> ListPageAsync(Guid? groundId, DateOnly? date, Guid? userId, string? status, string? search, PageRequest page, CancellationToken cancellationToken = default)
    {
        var filter = BuildFilter(groundId, date, userId, status, search);
        var rows = await _bookings.GetForAdminPageAsync(filter, page, cancellationToken);

        var nowUtc = DateTime.UtcNow;
        return rows.Map(b => ToResponse(b, nowUtc));
    }

    // Checks the query values and turns the UAE date into a UTC range.
    private static AdminBookingFilter BuildFilter(Guid? groundId, DateOnly? date, Guid? userId, string? status, string? search)
    {
        BookingStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<BookingStatus>(status, ignoreCase: true, out var value))
            {
                throw new ValidationException("Status must be Confirmed or Cancelled.");
            }
            parsedStatus = value;
        }

        DateTime? from = null;
        DateTime? to = null;
        if (date is { } day)
        {
            from = UaeTime.ToUtc(day, TimeOnly.MinValue);
            to = UaeTime.ToUtc(day.AddDays(1), TimeOnly.MinValue);
        }

        return new AdminBookingFilter(groundId, from, to, userId, parsedStatus, search);
    }

    public async Task<AdminBookingResponse> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var booking = await _bookings.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Booking not found.");
        return ToResponse(booking, DateTime.UtcNow);
    }

    public Task<AdminBookingResponse> RescheduleAsync(Guid id, RescheduleBookingRequest request, CancellationToken cancellationToken = default) =>
        _transactions.ExecuteAsync(async () =>
        {
            var booking = await _bookings.GetByIdAsync(id, cancellationToken)
                ?? throw new NotFoundException("Booking not found.");

            if (booking.Status != BookingStatus.Confirmed)
            {
                throw new ConflictException("A cancelled booking can't be moved.");
            }

            var nowUtc = DateTime.UtcNow;
            if (booking.SlotStartUtc <= nowUtc)
            {
                throw new ConflictException("This booking has already started and can't be moved.");
            }

            if (request.StartTime.Minute % SlotStepMinutes != 0 || request.StartTime.Second != 0)
            {
                throw new ValidationException("Start time must be on the hour.");
            }

            var startUtc = UaeTime.ToUtc(request.Date, request.StartTime);
            var endUtc = startUtc.AddMinutes(booking.DurationMinutes);

            if (startUtc <= nowUtc)
            {
                throw new ValidationException("The new time must be in the future.");
            }

            var openUtc = UaeTime.ToUtc(request.Date, booking.Ground.OpeningTime);
            var closeUtc = UaeTime.ToUtc(request.Date, booking.Ground.ClosingTime);
            if (startUtc < openUtc || endUtc > closeUtc)
            {
                throw new ValidationException("This time is outside the ground's opening hours.");
            }

            // Lock the ground so no other booking or block can be saved while the overlap check runs.
            await _bookings.LockGroundAsync(booking.GroundId, cancellationToken);

            var confirmed = await _bookings.GetOverlappingConfirmedAsync(booking.GroundId, startUtc, endUtc, booking.Id, cancellationToken);
            var blocks = await _blocks.GetOverlappingBlocksAsync(booking.GroundId, startUtc, endUtc, null, cancellationToken);
            if (confirmed.Count > 0 || blocks.Count > 0)
            {
                throw new ConflictException("This time overlaps another booking or a blocked slot.");
            }

            booking.SlotStartUtc = startUtc;
            booking.SlotEndUtc = endUtc;
            await _bookings.UpdateAsync(booking, cancellationToken);

            return ToResponse(booking, nowUtc);
        }, cancellationToken);

    public async Task<AdminBookingResponse> CancelAsync(Guid adminUserId, Guid id, CancellationToken cancellationToken = default)
    {
        var booking = await _bookings.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Booking not found.");

        if (booking.Status != BookingStatus.Confirmed)
        {
            throw new ConflictException("This booking is already cancelled.");
        }

        var nowUtc = DateTime.UtcNow;
        if (booking.SlotStartUtc <= nowUtc)
        {
            throw new ConflictException("This booking has already started and can't be cancelled.");
        }

        // The row is kept for the audit trail and revenue reports.
        booking.Status = BookingStatus.Cancelled;
        booking.CancelledAtUtc = nowUtc;
        booking.CancelledByUserId = adminUserId;

        await _bookings.UpdateAsync(booking, cancellationToken);
        return ToResponse(booking, nowUtc);
    }

    private static AdminBookingResponse ToResponse(Booking booking, DateTime nowUtc) =>
        new(
            booking.Id,
            booking.GroundId,
            booking.Ground.Name,
            booking.UserId,
            booking.User.FullName,
            booking.User.Email,
            booking.User.PhoneNumber,
            UaeTime.ToDate(booking.SlotStartUtc),
            UaeTime.ToTime(booking.SlotStartUtc),
            UaeTime.ToTime(booking.SlotEndUtc),
            booking.DurationMinutes,
            booking.Price,
            booking.Status.ToString(),
            booking.CancelledAtUtc,
            booking.Status == BookingStatus.Confirmed && booking.SlotStartUtc > nowUtc);
}
