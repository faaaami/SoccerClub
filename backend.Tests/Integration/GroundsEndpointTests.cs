using System.Net;
using System.Text.Json;
using backend.Domain.Entities;
using backend.Domain.Enums;
using backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace backend.Tests.Integration;

// Calls the real GET /api/v1/grounds endpoint against the test database.
[Collection(ApiCollection.Name)]
public class GroundsEndpointTests : IAsyncLifetime
{
    private readonly ApiTestFactory _factory;

    // Unique per test run, so the search only finds the ground this test created.
    private readonly string _groundName = $"Integration Ground {Guid.NewGuid():N}";
    private Guid _groundId;

    public GroundsEndpointTests(ApiTestFactory factory) => _factory = factory;

    // Runs before each test: create the ground the test will look for.
    public async Task InitializeAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var ground = new Ground
        {
            Name = _groundName,
            Address = "Test Street, Dubai",
            Emirate = UaeEmirate.Dubai,
            HourlyRate = 200m,
            OpeningTime = new TimeOnly(8, 0),
            ClosingTime = new TimeOnly(22, 0),
        };

        db.Grounds.Add(ground);
        await db.SaveChangesAsync();
        _groundId = ground.Id;
    }

    // Runs after each test: delete the ground so the test database stays clean.
    public async Task DisposeAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Grounds.Where(g => g.Id == _groundId).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task Searching_by_name_returns_the_matching_ground()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/grounds?search={Uri.EscapeDataString(_groundName)}&pageSize=5");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;
        var data = root.GetProperty("data");

        Assert.True(root.GetProperty("success").GetBoolean());
        Assert.Equal(1, data.GetProperty("totalCount").GetInt32());

        var items = data.GetProperty("items");
        Assert.Equal(1, items.GetArrayLength());
        Assert.Equal(_groundName, items[0].GetProperty("name").GetString());
        Assert.Equal("Dubai", items[0].GetProperty("emirate").GetString());
    }

    // InitializeAsync always creates one ground first, so a search that "matched everything"
    // would return at least 1. Getting 0 proves the text was treated as plain text:
    // not as SQL, and not as LIKE wildcards (% matches anything, _ matches any one character).
    [Theory]
    [InlineData("' OR 1=1 --")]
    [InlineData("'; DROP TABLE \"Grounds\"; --")]
    [InlineData("%")]
    [InlineData("_")]
    public async Task Search_text_is_treated_as_plain_text_not_sql(string search)
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/grounds?search={Uri.EscapeDataString(search)}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(0, json.RootElement.GetProperty("data").GetProperty("totalCount").GetInt32());
    }
}
