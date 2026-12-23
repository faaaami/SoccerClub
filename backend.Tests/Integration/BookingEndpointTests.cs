using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using backend.Application.DTOs.Bookings;
using backend.Application.Interfaces.Services;
using backend.Domain.Entities;
using backend.Domain.Enums;
using backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace backend.Tests.Integration;

// Calls the real POST /api/v1/bookings endpoint: the overlap rule is checked in the database,
// inside a transaction, so only an integration test can prove it works.
[Collection(ApiCollection.Name)]
public class BookingEndpointTests : IAsyncLifetime
{
    private readonly ApiTestFactory _factory;

    private Guid _groundId;
    private Guid _userId;
    private string _accessToken = string.Empty;

    public BookingEndpointTests(ApiTestFactory factory) => _factory = factory;

    // Runs before each test: a ground open 08:00-22:00 and a verified, active user with a real token.
    public async Task InitializeAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var ground = new Ground
        {
            Name = $"Booking Test Ground {Guid.NewGuid():N}",
            Address = "Test Street, Sharjah",
            Emirate = UaeEmirate.Sharjah,
            HourlyRate = 150m,
            OpeningTime = new TimeOnly(8, 0),
            ClosingTime = new TimeOnly(22, 0),
        };

        // The password is never used: the test gets its token straight from the app's token service.
        var user = new User
        {
            FullName = "Booking Tester",
            Email = $"booking.tester.{Guid.NewGuid():N}@example.com",
            PasswordHash = "not-used-in-tests",
            IsEmailVerified = true,
            EmailVerifiedAtUtc = DateTime.UtcNow,
        };

        db.Grounds.Add(ground);
        db.Users.Add(user);
        await db.SaveChangesAsync();

        _groundId = ground.Id;
        _userId = user.Id;
        _accessToken = scope.ServiceProvider.GetRequiredService<IJwtTokenService>().CreateToken(user).Token;
    }

    // Runs after each test: bookings first (they point at the ground and user), then the ground and user.
    public async Task DisposeAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Bookings.Where(b => b.GroundId == _groundId || b.UserId == _userId).ExecuteDeleteAsync();
        await db.Grounds.Where(g => g.Id == _groundId).ExecuteDeleteAsync();
        await db.Users.Where(u => u.Id == _userId).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task Booking_the_same_slot_twice_is_rejected()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);

        // Two days ahead, 10:00 UAE time, 60 minutes: always in the future and inside opening hours.
        var slot = new CreateBookingRequest(
            _groundId,
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)),
            new TimeOnly(10, 0),
            DurationMinutes: 60);

        var first = await client.PostAsJsonAsync("/api/v1/bookings", slot);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await client.PostAsJsonAsync("/api/v1/bookings", slot);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);

        using var json = JsonDocument.Parse(await second.Content.ReadAsStringAsync());
        Assert.False(json.RootElement.GetProperty("success").GetBoolean());

        // Only the first booking was saved.
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await db.Bookings.CountAsync(b => b.GroundId == _groundId));
    }

    // Different start times, so the database's unique index on (ground, start) can't catch this.
    // Only the overlap check in BookingService stops it.
    [Fact]
    public async Task Booking_a_partly_overlapping_slot_is_rejected()
    {
        using var client = LoggedInClient();

        var first = await client.PostAsJsonAsync("/api/v1/bookings", Slot(10, 90)); // 10:00-11:30
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var overlapping = await client.PostAsJsonAsync("/api/v1/bookings", Slot(11, 60)); // 11:00-12:00
        Assert.Equal(HttpStatusCode.Conflict, overlapping.StatusCode);
    }

    // Touching slots don't overlap: one ends at 11:00 exactly when the next starts.
    [Fact]
    public async Task Back_to_back_slots_are_both_allowed()
    {
        using var client = LoggedInClient();

        var first = await client.PostAsJsonAsync("/api/v1/bookings", Slot(10, 60)); // 10:00-11:00
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var next = await client.PostAsJsonAsync("/api/v1/bookings", Slot(11, 60)); // 11:00-12:00
        Assert.Equal(HttpStatusCode.Created, next.StatusCode);
    }

    // The default window is 30 days. 32 UTC days ahead is always past it, whatever the UAE date is today.
    [Fact]
    public async Task Booking_too_far_ahead_is_rejected()
    {
        using var client = LoggedInClient();

        var slot = new CreateBookingRequest(
            _groundId,
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(32)),
            new TimeOnly(10, 0),
            DurationMinutes: 60);

        var response = await client.PostAsJsonAsync("/api/v1/bookings", slot);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("30 days ahead", await MessageOf(response));
    }

    // The next full hour is always less than 60 minutes away, so it is inside the 1 hour lead time.
    // The lead time is checked before opening hours, so this holds at any time of day.
    [Fact]
    public async Task Booking_a_slot_that_starts_too_soon_is_rejected()
    {
        using var client = LoggedInClient();

        var nowUae = DateTime.UtcNow.AddHours(4);
        var nextHour = new DateTime(nowUae.Year, nowUae.Month, nowUae.Day, nowUae.Hour, 0, 0).AddHours(1);

        var slot = new CreateBookingRequest(
            _groundId,
            DateOnly.FromDateTime(nextHour),
            new TimeOnly(nextHour.Hour, 0),
            DurationMinutes: 60);

        var response = await client.PostAsJsonAsync("/api/v1/bookings", slot);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("at least 1 hour", await MessageOf(response));
    }

    [Fact]
    public async Task Cancelling_more_than_24_hours_ahead_is_allowed()
    {
        using var client = LoggedInClient();

        var created = await client.PostAsJsonAsync("/api/v1/bookings", Slot(10, 60));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        using var json = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        var data = json.RootElement.GetProperty("data");
        Assert.True(data.GetProperty("canCancel").GetBoolean());

        var cancel = await client.PostAsync($"/api/v1/bookings/{data.GetProperty("id").GetGuid()}/cancel", null);

        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
    }

    // The booking is saved straight to the database, about 5 hours ahead, which is inside the 24 hour cutoff.
    // Booking it through the API would depend on whether the ground is open at that hour when the test runs.
    [Fact]
    public async Task Cancelling_inside_the_cutoff_is_rejected()
    {
        var startUtc = DateTime.UtcNow.Date.AddHours(DateTime.UtcNow.Hour + 5);

        Guid bookingId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var booking = new Booking
            {
                UserId = _userId,
                GroundId = _groundId,
                SlotStartUtc = startUtc,
                SlotEndUtc = startUtc.AddMinutes(60),
                DurationMinutes = 60,
                Price = 150m,
                Status = BookingStatus.Confirmed,
                CreatedAtUtc = DateTime.UtcNow,
            };
            db.Bookings.Add(booking);
            await db.SaveChangesAsync();
            bookingId = booking.Id;
        }

        using var client = LoggedInClient();
        var cancel = await client.PostAsync($"/api/v1/bookings/{bookingId}/cancel", null);

        Assert.Equal(HttpStatusCode.Conflict, cancel.StatusCode);
        Assert.Contains("24 hours", await MessageOf(cancel));

        // Still confirmed.
        using var check = _factory.Services.CreateScope();
        var saved = await check.ServiceProvider.GetRequiredService<AppDbContext>().Bookings.SingleAsync(b => b.Id == bookingId);
        Assert.Equal(BookingStatus.Confirmed, saved.Status);
    }

    private static async Task<string> MessageOf(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("message").GetString() ?? string.Empty;
    }

    private HttpClient LoggedInClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        return client;
    }

    // Two days ahead (always in the future), on the hour, inside the 08:00-22:00 opening hours.
    private CreateBookingRequest Slot(int startHour, int durationMinutes) => new(
        _groundId,
        DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)),
        new TimeOnly(startHour, 0),
        durationMinutes);

    [Fact]
    public async Task Booking_without_logging_in_is_rejected()
    {
        using var client = _factory.CreateClient();

        var slot = new CreateBookingRequest(
            _groundId,
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)),
            new TimeOnly(12, 0),
            DurationMinutes: 60);

        var response = await client.PostAsJsonAsync("/api/v1/bookings", slot);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
