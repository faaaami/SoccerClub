using backend.Domain.Entities;

namespace backend.Application.Interfaces.Repositories;

public interface IPasswordResetTokenRepository
{
    Task AddAsync(PasswordResetToken token, CancellationToken cancellationToken = default);

    // Marks the token as used, but only if it is unused and not expired. The check and the update
    // are one database statement, so two requests with the same link can't both succeed.
    // Returns the token's user, or null if the token can't be used.
    Task<Guid?> TryUseAsync(string tokenHash, DateTime nowUtc, CancellationToken cancellationToken = default);

    // Marks every unused token for the user as used, so older links stop working.
    Task InvalidateAllForUserAsync(Guid userId, DateTime nowUtc, CancellationToken cancellationToken = default);
}
