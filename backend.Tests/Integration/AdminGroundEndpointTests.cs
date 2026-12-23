using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using backend.Application.Common.Scheduling;
using backend.Application.DTOs.Admin.Grounds;
using backend.Application.Interfaces.Services;
using backend.Domain.Entities;
using backend.Domain.Enums;
using backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace backend.Tests.Integration;

// An admin can't change a ground in a way that breaks bookings customers already have.
[Collection(ApiCollection.Name)]
public class AdminGroundEndpointTests : IAsyncLifetime
{
    private readonly ApiTestFactory _factory;

    private Guid _groundId;
    private Guid _adminId;
    private Guid _customerId;
    private Guid _bookingId;
    private string _adminToken = string.Empty;

    public AdminGroundEndpointTests(ApiTestFactory factory) => _factory = factory;

    // Runs before each test: a ground open 08:00-22:00 with one upcoming 60 minute booking
    // two days from now at 10:00-11:00 UAE time, plus an admin to make the changes.
    public async Task InitializeAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var ground = new Ground
        {
            Name = $"Admin Test Ground {Guid.NewGuid():N}",
            Address = "Test Street, Dubai",
            Emirate = UaeEmirate.Dubai,
            HourlyRate = 200m,
            OpeningTime = new TimeOnly(8, 0),
            ClosingTime = new TimeOnly(22, 0),
        };

        var admin = NewUser("Ground Admin", UserRole.Admin);
        var customer = NewUser("Ground Customer", UserRole.User);

        var startUtc = UaeTime.ToUtc(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)), new TimeOnly(10, 0));
        var booking = new Booking
        {
            UserId = customer.Id,
            GroundId = ground.Id,
            SlotStartUtc = startUtc,
            SlotEndUtc = startUtc.AddMinutes(60),
            DurationMinutes = 60,
            Price = 200m,
            Status = BookingStatus.Confirmed,
            CreatedAtUtc = DateTime.UtcNow,
        };

        db.Grounds.Add(ground);
        db.Users.AddRange(admin, customer);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        _groundId = ground.Id;
        _adminId = admin.Id;
        _customerId = customer.Id;
        _bookingId = booking.Id;
        _adminToken = scope.ServiceProvider.GetRequiredService<IJwtTokenService>().CreateToken(admin).Token;
    }

    public async Task DisposeAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Bookings.Where(b => b.GroundId == _groundId).ExecuteDeleteAsync();
        await db.Grounds.Where(g => g.Id == _groundId).ExecuteDeleteAsync();
        await db.Users.Where(u => u.Id == _adminId || u.Id == _customerId).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task Opening_later_than_an_upcoming_booking_is_rejected()
    {
        using var client = AdminClient();

        // Opening at 12:00 would leave the 10:00 booking outside the hours.
        var response = await client.PutAsJsonAsync($"/api/v1/admin/grounds/{_groundId}", Details(open: 12, close: 22));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("1 upcoming booking", await MessageOf(response));

        // Nothing was saved.
        var ground = await LoadGroundAsync();
        Assert.Equal(new TimeOnly(8, 0), ground.OpeningTime);
    }

    [Fact]
    public async Task Changing_hours_that_still_fit_every_booking_is_allowed()
    {
        using var client = AdminClient();

        var response = await client.PutAsJsonAsync($"/api/v1/admin/grounds/{_groundId}", Details(open: 9, close: 20));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new TimeOnly(9, 0), (await LoadGroundAsync()).OpeningTime);
    }

    [Fact]
    public async Task Turning_off_a_session_length_that_is_booked_is_rejected()
    {
        using var client = AdminClient();

        var response = await client.PutAsJsonAsync(
            $"/api/v1/admin/grounds/{_groundId}",
            Details(open: 8, close: 22, allowsSixty: false));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.True((await LoadGroundAsync()).AllowsSixtyMinutes);
    }

    [Fact]
    public async Task Deactivating_a_ground_with_upcoming_bookings_is_rejected_until_they_are_cancelled()
    {
        using var client = AdminClient();

        var blocked = await client.PatchAsJsonAsync($"/api/v1/admin/grounds/{_groundId}/status", new SetGroundStatusRequest(false));
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.True((await LoadGroundAsync()).IsActive);

        // Once the booking is cancelled, nothing is left in the way.
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Bookings
                .Where(b => b.Id == _bookingId)
                .ExecuteUpdateAsync(b => b.SetProperty(x => x.Status, BookingStatus.Cancelled));
        }

        var allowed = await client.PatchAsJsonAsync($"/api/v1/admin/grounds/{_groundId}/status", new SetGroundStatusRequest(false));
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        Assert.False((await LoadGroundAsync()).IsActive);
    }

    private static User NewUser(string name, UserRole role) => new()
    {
        FullName = name,
        Email = $"{role.ToString().ToLowerInvariant()}.{Guid.NewGuid():N}@example.com",
        PasswordHash = "not-used-in-tests",
        Role = role,
        IsEmailVerified = true,
        EmailVerifiedAtUtc = DateTime.UtcNow,
    };

    private HttpClient AdminClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _adminToken);
        return client;
    }

    // The ground's current details, with only the hours (and optionally 60 minute sessions) changed.
    private static GroundDetailsRequest Details(int open, int close, bool allowsSixty = true) => new(
        Name: "Admin Test Ground (edited)",
        Description: null,
        Address: "Test Street, Dubai",
        Emirate: "Dubai",
        HourlyRate: 200m,
        AllowsSixtyMinutes: allowsSixty,
        AllowsNinetyMinutes: true,
        OpeningTime: new TimeOnly(open, 0),
        ClosingTime: new TimeOnly(close, 0));

    private async Task<Ground> LoadGroundAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Grounds.AsNoTracking().SingleAsync(g => g.Id == _groundId);
    }

    private static async Task<string> MessageOf(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("message").GetString() ?? string.Empty;
    }
}
