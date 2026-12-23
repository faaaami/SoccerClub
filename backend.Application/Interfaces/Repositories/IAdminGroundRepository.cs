using backend.Application.Common.Paging;
using backend.Application.Common.Scheduling;
using backend.Application.DTOs.Admin.Grounds;
using backend.Domain.Entities;
using backend.Domain.Enums;

namespace backend.Application.Interfaces.Repositories;

public interface IAdminGroundRepository
{
    Task<PagedResult<AdminGroundRow>> SearchAsync(string? search, UaeEmirate? emirate, bool? active, PageRequest page, CancellationToken cancellationToken = default);
    // Every ground, id and name only, ordered by name. Small enough to send whole.
    Task<IReadOnlyList<AdminGroundOption>> GetOptionsAsync(CancellationToken cancellationToken = default);

    // Tracked, with photos loaded, so it can be changed and saved.
    Task<Ground?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> HasBookingsAsync(Guid groundId, CancellationToken cancellationToken = default);
    // Confirmed bookings on the ground that haven't finished by fromUtc, soonest first.
    Task<IReadOnlyList<TimeRange>> GetUpcomingConfirmedBookingsAsync(Guid groundId, DateTime fromUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BlockRow>> GetBlocksFromAsync(Guid groundId, DateTime fromUtc, CancellationToken cancellationToken = default);

    Task AddAsync(Ground ground, CancellationToken cancellationToken = default);
    Task UpdateAsync(Ground ground, CancellationToken cancellationToken = default);
    Task DeleteAsync(Ground ground, CancellationToken cancellationToken = default);

    Task<GroundPhoto?> GetPhotoAsync(Guid groundId, Guid photoId, CancellationToken cancellationToken = default);
    Task AddPhotoAsync(GroundPhoto photo, CancellationToken cancellationToken = default);
    Task UpdatePhotoAsync(GroundPhoto photo, CancellationToken cancellationToken = default);
    Task DeletePhotoAsync(GroundPhoto photo, CancellationToken cancellationToken = default);
}
