using backend.Application.Common.Exceptions;
using backend.Application.Common.Paging;
using backend.Application.DTOs.Grounds;
using backend.Application.Interfaces.Repositories;
using backend.Application.Interfaces.Services;
using backend.Domain.Enums;

namespace backend.Application.Services;

public class GroundService : IGroundService
{
    private readonly IGroundRepository _grounds;

    public GroundService(IGroundRepository grounds)
    {
        _grounds = grounds;
    }

    public async Task<PagedResult<GroundSummaryResponse>> GetGroundsAsync(UaeEmirate? emirate, string? search, PageRequest page, CancellationToken cancellationToken = default)
    {
        var rows = await _grounds.GetActivePageAsync(emirate, search, page, cancellationToken);

        return rows.Map(g => new GroundSummaryResponse(
            g.Id,
            g.Name,
            g.Emirate.ToString(),
            g.Address,
            g.HourlyRate,
            g.PrimaryPhotoUrl));
    }

    public async Task<GroundStatsResponse> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        var stats = await _grounds.GetActiveStatsAsync(cancellationToken);

        // Same order as the UaeEmirate enum, which is the order the site lists emirates in.
        var emirates = stats.Emirates
            .OrderBy(e => e.Emirate)
            .Select(e => new EmirateGroundCount(e.Emirate.ToString(), e.Count))
            .ToList();

        return new GroundStatsResponse(stats.TotalGrounds, stats.LowestHourlyRate, emirates);
    }

    public async Task<GroundDetailResponse> GetGroundAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var ground = await _grounds.GetActiveByIdAsync(id, cancellationToken)
                     ?? throw new NotFoundException("Ground not found.");

        var photos = ground.Photos
            .Select(p => new GroundPhotoResponse(p.Id, p.ImageUrl, p.SortOrder))
            .ToList();

        return new GroundDetailResponse(
            ground.Id,
            ground.Name,
            ground.Description,
            ground.Address,
            ground.Emirate.ToString(),
            ground.HourlyRate,
            ground.AllowsSixtyMinutes,
            ground.AllowsNinetyMinutes,
            Price60: ground.HourlyRate,
            Price90: ground.AllowsNinetyMinutes ? Math.Round(ground.HourlyRate * 1.5m, 2) : null,
            ground.OpeningTime,
            ground.ClosingTime,
            photos);
    }
}