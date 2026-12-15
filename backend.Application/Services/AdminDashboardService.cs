using backend.Application.Common.Exceptions;
using backend.Application.Common.Scheduling;
using backend.Application.DTOs.Admin;
using backend.Application.Interfaces.Repositories;
using backend.Application.Interfaces.Services;
using backend.Domain.Enums;

namespace backend.Application.Services;

public class AdminDashboardService : IAdminDashboardService
{
    private const int MaxRangeDays = 90;
    private const int UpcomingCount = 10;

    private readonly IAdminDashboardRepository _repository;

    public AdminDashboardService(IAdminDashboardRepository repository)
    {
        _repository = repository;
    }

    public async Task<AdminDashboardResponse> GetDashboardAsync(DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default)
    {
        var today = UaeTime.ToDate(DateTime.UtcNow);
        var start = from ?? today;
        var end = to ?? start.AddDays(7);

        if (end < start)
        {
            throw new ValidationException("The 'to' date must be on or after the 'from' date.");
        }

        var dayCount = end.DayNumber - start.DayNumber + 1;
        if (dayCount > MaxRangeDays)
        {
            throw new ValidationException($"The date range can be at most {MaxRangeDays} days.");
        }

        var nowUtc = DateTime.UtcNow;
        var fromUtc = UaeTime.ToUtc(start, TimeOnly.MinValue);
        var toUtc = UaeTime.ToUtc(end.AddDays(1), TimeOnly.MinValue);

        var bookings = await _repository.GetBookingsStartingBetweenAsync(fromUtc, toUtc, cancellationToken);
        var grounds = await _repository.GetActiveGroundsAsync(cancellationToken);
        var verifiedUsers = await _repository.CountVerifiedUsersAsync(cancellationToken);
        var registrations = await _repository.CountRegistrationsAsync(fromUtc, toUtc, cancellationToken);
        var upcoming = await _repository.GetUpcomingConfirmedAsync(nowUtc, UpcomingCount, cancellationToken);

        var confirmed = bookings.Where(b => b.Status == BookingStatus.Confirmed).ToList();
        var cancelled = bookings.Where(b => b.Status == BookingStatus.Cancelled).ToList();

        var totals = new DashboardTotals(
            confirmed.Count,
            cancelled.Count,
            confirmed.Sum(b => b.Price),
            grounds.Count,
            verifiedUsers,
            registrations);

        var daily = Enumerable.Range(0, dayCount)
            .Select(offset => start.AddDays(offset))
            .Select(day =>
            {
                var dayBookings = bookings.Where(b => UaeTime.ToDate(b.SlotStartUtc) == day).ToList();
                return new DailyPoint(
                    day,
                    dayBookings.Count(b => b.Status == BookingStatus.Confirmed),
                    dayBookings.Count(b => b.Status == BookingStatus.Cancelled),
                    dayBookings.Where(b => b.Status == BookingStatus.Confirmed).Sum(b => b.Price));
            })
            .ToList();

        var utilisation = grounds.Select(g =>
        {
            var bookedHours = confirmed
                .Where(b => b.GroundId == g.Id)
                .Sum(b => b.DurationMinutes) / 60m;

            var openHours = (decimal)(g.Closing - g.Opening).TotalHours * dayCount;
            var percent = openHours == 0 ? 0 : Math.Round(bookedHours / openHours * 100, 1);

            return new GroundUtilisation(g.Id, g.Name, Math.Round(bookedHours, 2), Math.Round(openHours, 2), percent);
        }).ToList();

        var upcomingItems = upcoming.Select(u => new UpcomingBooking(
            u.Id,
            u.GroundName,
            u.UserName,
            u.UserEmail,
            UaeTime.ToDate(u.SlotStartUtc),
            UaeTime.ToTime(u.SlotStartUtc),
            UaeTime.ToTime(u.SlotEndUtc),
            u.Price)).ToList();

        return new AdminDashboardResponse(start, end, totals, daily, utilisation, upcomingItems);
    }
}