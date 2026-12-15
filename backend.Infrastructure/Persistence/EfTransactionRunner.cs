using backend.Application.Interfaces.Repositories;

namespace backend.Infrastructure.Persistence;

public class EfTransactionRunner : ITransactionRunner
{
    private readonly AppDbContext _db;

    public EfTransactionRunner(AppDbContext db)
    {
        _db = db;
    }

    // If the work throws, the transaction is disposed without committing, which rolls it back.
    public async Task<T> ExecuteAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var result = await work();

        await transaction.CommitAsync(cancellationToken);

        return result;
    }
}
