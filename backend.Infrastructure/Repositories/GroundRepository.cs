using backend.Application.Common.Paging;
using backend.Application.DTOs.Grounds;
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

    public Task<PagedResult<GroundSummaryRow>> GetActivePageAsync(UaeEmirate? emirate, string? search, PageRequest page, CancellationToken cancellationToken = default)
    {
        var query = _db.Grounds
            .AsNoTracking()
            .Where(g => g.IsActive);

        if (emirate is not null)
        {
            query = query.Where(g => g.Emirate == emirate.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{EscapeLike(search.Trim())}%";
            query = query.Where(g => EF.Functions.ILike(g.Name, pattern) || EF.Functions.ILike(g.Address, pattern));
        }

        return query
            // Id breaks ties, so two grounds with the same name never swap pages.
            .OrderBy(g => g.Name)
            .ThenBy(g => g.Id)
            .Select(g => new GroundSummaryRow(
                g.Id,
                g.Name,
                g.Emirate,
                g.Address,
                g.HourlyRate,
                g.Photos.OrderBy(p => p.SortOrder).Select(p => p.ImageUrl).FirstOrDefault()))
            .ToPagedResultAsync(page, cancellationToken);
    }

    public async Task<GroundStatsRow> GetActiveStatsAsync(CancellationToken cancellationToken = default)
    {
        var active = _db.Grounds.AsNoTracking().Where(g => g.IsActive);

        var perEmirate = await active
            .GroupBy(g => g.Emirate)
            .Select(group => new { Emirate = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        // MIN over no rows is NULL, so the cast lets "no grounds" come back as null instead of throwing.
        var lowest = await active.MinAsync(g => (decimal?)g.HourlyRate, cancellationToken);

        return new GroundStatsRow(
            perEmirate.Sum(e => e.Count),
            lowest,
            perEmirate.Select(e => (e.Emirate, e.Count)).ToList());
    }

    public Task<Ground?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Grounds
            .AsNoTracking()
            .Include(g => g.Photos.OrderBy(p => p.SortOrder))
            .FirstOrDefaultAsync(g => g.Id == id && g.IsActive, cancellationToken);

    // Stops % and _ typed by a visitor from acting as LIKE wildcards.
    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
