namespace backend.Application.Interfaces.Repositories;

// Runs work inside one database transaction. Everything in the work commits together, or nothing does.
public interface ITransactionRunner
{
    Task<T> ExecuteAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken = default);
}
