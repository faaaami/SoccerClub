using backend.Application.Interfaces.Repositories;
using backend.Domain.Entities;
using backend.Domain.Enums;
using backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace backend.Infrastructure.Repositories;

public class GroundRepository : IGroundRepository
{
    private readonly AppDbContext _db;

    public GroundRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Ground>> GetActiveAsync(UaeEmirate? emirate, CancellationToken cancellationToken = default)
    {
        var query = _db.Grounds
            .AsNoTracking()
            .Where(g => g.IsActive);

        if (emirate is not null)
        {
            query = query.Where(g => g.Emirate == emirate.Value);
        }

        return await query
            .Include(g => g.Photos.OrderBy(p => p.SortOrder))
            .OrderBy(g => g.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<Ground?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Grounds
            .AsNoTracking()
            .Include(g => g.Photos.OrderBy(p => p.SortOrder))
            .FirstOrDefaultAsync(g => g.Id == id && g.IsActive, cancellationToken);
}