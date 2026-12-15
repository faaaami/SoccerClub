using backend.Application.DTOs.Grounds;
using backend.Domain.Enums;

namespace backend.Application.Interfaces.Services;

public interface IGroundService
{
    Task<IReadOnlyList<GroundSummaryResponse>> GetGroundsAsync(UaeEmirate? emirate, CancellationToken cancellationToken = default);
    Task<GroundDetailResponse> GetGroundAsync(Guid id, CancellationToken cancellationToken = default);
}