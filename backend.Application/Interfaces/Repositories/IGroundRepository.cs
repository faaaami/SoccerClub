using backend.Domain.Entities;
using backend.Domain.Enums;

namespace backend.Application.Interfaces.Repositories;

public interface IGroundRepository
{
    Task<IReadOnlyList<Ground>> GetActiveAsync(UaeEmirate? emirate, CancellationToken cancellationToken = default);
    Task<Ground?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken = default);
}