using backend.Application.Common.Exceptions;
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

    public async Task<IReadOnlyList<GroundSummaryResponse>> GetGroundsAsync(UaeEmirate? emirate, CancellationToken cancellationToken = default)
    {
        var grounds = await _grounds.GetActiveAsync(emirate, cancellationToken);

        return grounds
            .Select(g => new GroundSummaryResponse(
                g.Id,
                g.Name,
                g.Emirate.ToString(),
                g.Address,
                g.HourlyRate,
                g.Photos.FirstOrDefault()?.ImageUrl))
            .ToList();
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