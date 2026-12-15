using backend.Application.DTOs.Admin.BlockedSlots;

namespace backend.Application.Interfaces.Services;

public interface IAdminBlockedSlotService
{
    Task<IReadOnlyList<BlockedSlotResponse>> ListAsync(Guid? groundId, DateOnly? date, CancellationToken cancellationToken = default);
    Task<BlockedSlotResponse> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<BlockedSlotResponse> CreateAsync(Guid adminUserId, BlockedSlotRequest request, CancellationToken cancellationToken = default);
    Task<BlockedSlotResponse> UpdateAsync(Guid id, BlockedSlotRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}