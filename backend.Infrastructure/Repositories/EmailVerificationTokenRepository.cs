using backend.Application.Interfaces.Repositories;
using backend.Domain.Entities;
using backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace backend.Infrastructure.Repositories;

public class EmailVerificationTokenRepository : IEmailVerificationTokenRepository
{
    private readonly AppDbContext _db;

    public EmailVerificationTokenRepository(AppDbContext db)
    {
        _db = db;
    }

    // Adds the token and saves it immediately.
    public async Task AddAsync(EmailVerificationToken token, CancellationToken cancellationToken = default)
    {
        _db.EmailVerificationTokens.Add(token);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<EmailVerificationToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        _db.EmailVerificationTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

    // Saves changes to an existing token immediately.
    public async Task UpdateAsync(EmailVerificationToken token, CancellationToken cancellationToken = default)
    {
        _db.EmailVerificationTokens.Update(token);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
