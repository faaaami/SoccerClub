using backend.Application.Common.Paging;
using backend.Application.DTOs.Grounds;
using backend.Domain.Entities;
using backend.Domain.Enums;

namespace backend.Application.Interfaces.Repositories;

public interface IGroundRepository
{
    // Active grounds only, ordered by name. Search matches the name or address, ignoring case.
    Task<PagedResult<GroundSummaryRow>> GetActivePageAsync(UaeEmirate? emirate, string? search, PageRequest page, CancellationToken cancellationToken = default);
    Task<GroundStatsRow> GetActiveStatsAsync(CancellationToken cancellationToken = default);
    Task<Ground?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
