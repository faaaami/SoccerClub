using backend.Application.Common.Paging;
using backend.Application.DTOs.Admin.Grounds;

namespace backend.Application.Interfaces.Services;

public interface IAdminGroundService
{
    Task<PagedResult<AdminGroundSummary>> SearchAsync(string? search, string? emirate, string? active, PageRequest page, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminGroundOption>> GetOptionsAsync(CancellationToken cancellationToken = default);
    Task<AdminGroundDetail> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AdminGroundDetail> CreateAsync(GroundDetailsRequest request, CancellationToken cancellationToken = default);
    Task<AdminGroundDetail> UpdateAsync(Guid id, GroundDetailsRequest request, CancellationToken cancellationToken = default);
    Task<AdminGroundDetail> SetStatusAsync(Guid id, bool? isActive, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AdminGroundPhoto>> ListPhotosAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AdminGroundPhoto> AddPhotoAsync(Guid id, GroundPhotoRequest request, CancellationToken cancellationToken = default);
    Task<AdminGroundPhoto> UpdatePhotoAsync(Guid id, Guid photoId, GroundPhotoRequest request, CancellationToken cancellationToken = default);
    Task DeletePhotoAsync(Guid id, Guid photoId, CancellationToken cancellationToken = default);
}
