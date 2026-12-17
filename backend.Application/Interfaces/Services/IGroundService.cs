using backend.Application.Common.Paging;
using backend.Application.DTOs.Grounds;
using backend.Domain.Enums;

namespace backend.Application.Interfaces.Services;

public interface IGroundService
{
    Task<PagedResult<GroundSummaryResponse>> GetGroundsAsync(UaeEmirate? emirate, string? search, PageRequest page, CancellationToken cancellationToken = default);
    Task<GroundStatsResponse> GetStatsAsync(CancellationToken cancellationToken = default);
    Task<GroundDetailResponse> GetGroundAsync(Guid id, CancellationToken cancellationToken = default);
}
