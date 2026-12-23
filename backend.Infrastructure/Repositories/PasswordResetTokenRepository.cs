using backend.Application.Interfaces.Repositories;
using backend.Domain.Entities;
using backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace backend.Infrastructure.Repositories;

public class PasswordResetTokenRepository : IPasswordResetTokenRepository
{
    private readonly AppDbContext _db;

    public PasswordResetTokenRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(PasswordResetToken token, CancellationToken cancellationToken = default)
    {
        _db.PasswordResetTokens.Add(token);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<Guid?> TryUseAsync(string tokenHash, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        // UPDATE ... WHERE "UsedAtUtc" IS NULL: if two requests race, only one of them changes the row.
        var used = await _db.PasswordResetTokens
            .Where(t => t.TokenHash == tokenHash && t.UsedAtUtc == null && t.ExpiresAtUtc > nowUtc)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAtUtc, nowUtc), cancellationToken);

        if (used == 0)
        {
            return null;
        }

        return await _db.PasswordResetTokens
            .Where(t => t.TokenHash == tokenHash)
            .Select(t => (Guid?)t.UserId)
            .FirstAsync(cancellationToken);
    }

    public Task InvalidateAllForUserAsync(Guid userId, DateTime nowUtc, CancellationToken cancellationToken = default) =>
        _db.PasswordResetTokens
            .Where(t => t.UserId == userId && t.UsedAtUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAtUtc, nowUtc), cancellationToken);
}
