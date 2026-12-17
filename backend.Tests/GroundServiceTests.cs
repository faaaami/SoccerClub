using backend.Application.Common.Paging;
using backend.Application.DTOs.Grounds;
using backend.Application.Interfaces.Repositories;
using backend.Application.Services;
using backend.Domain.Entities;
using backend.Domain.Enums;
using Xunit;

namespace backend.Tests;

// A hand-written stand-in for the database. The test sets the answer it should return.
public class FakeGroundRepository : IGroundRepository
{
    public PagedResult<GroundSummaryRow>? PageToReturn { get; set; }
    public GroundStatsRow? StatsToReturn { get; set; }

    public Task<PagedResult<GroundSummaryRow>> GetActivePageAsync(
        UaeEmirate? emirate, string? search, PageRequest page, CancellationToken cancellationToken = default)
        => Task.FromResult(PageToReturn!);

    public Task<GroundStatsRow> GetActiveStatsAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(StatsToReturn!);

    // Not used by these tests.
    public Task<Ground?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}

public class GroundServiceTests
{
    [Fact]
    public async Task GetGroundsAsync_maps_rows_to_responses_and_keeps_paging()
    {
        var id = Guid.NewGuid();
        var fake = new FakeGroundRepository
        {
            PageToReturn = new PagedResult<GroundSummaryRow>(
                [new GroundSummaryRow(id, "Al Nahda Arena", UaeEmirate.Dubai, "Al Nahda", 250m, "https://example.com/a.jpg")],
                Page: 2, PageSize: 12, TotalCount: 13)
        };
        var service = new GroundService(fake);

        var result = await service.GetGroundsAsync(null, null, new PageRequest(page: 2));

        Assert.Equal(13, result.TotalCount);
        Assert.Equal(2, result.Page);
        Assert.Single(result.Items);
        Assert.Equal(id, result.Items[0].Id);
        Assert.Equal("Al Nahda Arena", result.Items[0].Name);
        Assert.Equal("Dubai", result.Items[0].Emirate);
        Assert.Equal(250m, result.Items[0].HourlyRate);
    }

    [Fact]
    public async Task GetStatsAsync_lists_emirates_in_enum_order_not_database_order()
    {
        // The database returns Dubai before Abu Dhabi. The service must put them in enum order.
        var fake = new FakeGroundRepository
        {
            StatsToReturn = new GroundStatsRow(
                TotalGrounds: 5,
                LowestHourlyRate: 140m,
                Emirates: [(UaeEmirate.Dubai, 3), (UaeEmirate.AbuDhabi, 2)])
        };
        var service = new GroundService(fake);

        var result = await service.GetStatsAsync();

        Assert.Equal(5, result.TotalGrounds);
        Assert.Equal(140m, result.LowestHourlyRate);
        Assert.Equal(["AbuDhabi", "Dubai"], result.Emirates.Select(e => e.Emirate));
        Assert.Equal(2, result.Emirates[0].GroundCount);
    }
}
