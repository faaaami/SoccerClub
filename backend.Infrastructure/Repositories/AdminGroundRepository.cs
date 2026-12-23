using backend.Application.Common.Paging;
using backend.Application.Common.Exceptions;
using backend.Application.Common.Scheduling;
using backend.Application.DTOs.Admin.Grounds;
using backend.Application.Interfaces.Repositories;
using backend.Domain.Entities;
using backend.Domain.Enums;
using backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace backend.Infrastructure.Repositories;

public class AdminGroundRepository : IAdminGroundRepository
{
    private readonly AppDbContext _db;

    public AdminGroundRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<PagedResult<AdminGroundRow>> SearchAsync(string? search, UaeEmirate? emirate, bool? active, PageRequest page, CancellationToken cancellationToken = default)
    {
        IQueryable<Ground> query = _db.Grounds.AsNoTracking();

        if (search is not null)
        {
            var pattern = $"%{EscapeLike(search)}%";
            query = query.Where(g => EF.Functions.ILike(g.Name, pattern) || EF.Functions.ILike(g.Address, pattern));
        }

        if (emirate is not null)
        {
            query = query.Where(g => g.Emirate == emirate.Value);
        }

        if (active is not null)
        {
            query = query.Where(g => g.IsActive == active.Value);
        }

        return query
            .OrderBy(g => g.Name)
            .ThenBy(g => g.Id)
            .Select(g => new AdminGroundRow(
                g.Id,
                g.Name,
                g.Address,
                g.Emirate,
                g.HourlyRate,
                g.IsActive,
                g.Photos.Count(),
                g.Bookings.Any()))
            .ToPagedResultAsync(page, cancellationToken);
    }

    public async Task<IReadOnlyList<AdminGroundOption>> GetOptionsAsync(CancellationToken cancellationToken = default) =>
        await _db.Grounds
            .AsNoTracking()
            .OrderBy(g => g.Name)
            .ThenBy(g => g.Id)
            .Select(g => new AdminGroundOption(g.Id, g.Name, g.IsActive))
            .ToListAsync(cancellationToken);

    public Task<Ground?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Grounds
            .Include(g => g.Photos)
            .FirstOrDefaultAsync(g => g.Id == id, cancellationToken);

    public Task<bool> HasBookingsAsync(Guid groundId, CancellationToken cancellationToken = default) =>
        _db.Bookings.AnyAsync(b => b.GroundId == groundId, cancellationToken);

    public async Task<IReadOnlyList<TimeRange>> GetUpcomingConfirmedBookingsAsync(Guid groundId, DateTime fromUtc, CancellationToken cancellationToken = default) =>
        await _db.Bookings
            .AsNoTracking()
            .Where(b => b.GroundId == groundId && b.Status == BookingStatus.Confirmed && b.SlotEndUtc > fromUtc)
            .OrderBy(b => b.SlotStartUtc)
            .Select(b => new TimeRange(b.SlotStartUtc, b.SlotEndUtc))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<BlockRow>> GetBlocksFromAsync(Guid groundId, DateTime fromUtc, CancellationToken cancellationToken = default) =>
        await _db.BlockedSlots
            .AsNoTracking()
            .Where(s => s.GroundId == groundId && s.EndUtc > fromUtc)
            .OrderBy(s => s.StartUtc)
            .Select(s => new BlockRow(s.Id, s.StartUtc, s.EndUtc, s.Reason))
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Ground ground, CancellationToken cancellationToken = default)
    {
        _db.Grounds.Add(ground);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task UpdateAsync(Ground ground, CancellationToken cancellationToken = default) =>
        _db.SaveChangesAsync(cancellationToken);

    public async Task DeleteAsync(Ground ground, CancellationToken cancellationToken = default)
    {
        // Photos and blocked slots are removed by the database cascade.
        _db.Grounds.Remove(ground);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<GroundPhoto?> GetPhotoAsync(Guid groundId, Guid photoId, CancellationToken cancellationToken = default) =>
        _db.GroundPhotos.FirstOrDefaultAsync(p => p.Id == photoId && p.GroundId == groundId, cancellationToken);

    public async Task AddPhotoAsync(GroundPhoto photo, CancellationToken cancellationToken = default)
    {
        _db.GroundPhotos.Add(photo);
        await SaveWithSortOrderCheckAsync(cancellationToken);
    }

    public Task UpdatePhotoAsync(GroundPhoto photo, CancellationToken cancellationToken = default) =>
        SaveWithSortOrderCheckAsync(cancellationToken);

    public async Task DeletePhotoAsync(GroundPhoto photo, CancellationToken cancellationToken = default)
    {
        _db.GroundPhotos.Remove(photo);
        await _db.SaveChangesAsync(cancellationToken);
    }

    // The database allows one photo per sort order on each ground. A clash becomes a 409.
    private async Task SaveWithSortOrderCheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("Another photo on this ground already uses that sort order.");
        }
    }

    // Escapes the characters LIKE treats as wildcards, so a search for "50%" matches literally.
    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
