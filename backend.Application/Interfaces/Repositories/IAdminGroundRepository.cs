using backend.Application.DTOs.Admin.Grounds;
using backend.Domain.Entities;
using backend.Domain.Enums;

namespace backend.Application.Interfaces.Repositories;

public interface IAdminGroundRepository
{
    Task<IReadOnlyList<AdminGroundRow>> SearchAsync(string? search, UaeEmirate? emirate, bool? active, CancellationToken cancellationToken = default);

    // Tracked, with photos loaded, so it can be changed and saved.
    Task<Ground?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> HasBookingsAsync(Guid groundId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BlockRow>> GetBlocksFromAsync(Guid groundId, DateTime fromUtc, CancellationToken cancellationToken = default);

    Task AddAsync(Ground ground, CancellationToken cancellationToken = default);
    Task UpdateAsync(Ground ground, CancellationToken cancellationToken = default);
    Task DeleteAsync(Ground ground, CancellationToken cancellationToken = default);

    Task<GroundPhoto?> GetPhotoAsync(Guid groundId, Guid photoId, CancellationToken cancellationToken = default);
    Task AddPhotoAsync(GroundPhoto photo, CancellationToken cancellationToken = default);
    Task UpdatePhotoAsync(GroundPhoto photo, CancellationToken cancellationToken = default);
    Task DeletePhotoAsync(GroundPhoto photo, CancellationToken cancellationToken = default);
}
