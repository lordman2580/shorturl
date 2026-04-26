using System.Data.Common;

namespace ShortUrl.Application.Abstractions.Persistence;

/// <summary>
/// Wraps a single open <see cref="DbConnection"/> + optional ambient transaction.
/// Repositories MUST take their connection/transaction from here so all calls
/// in one request share one connection (Npgsql forbids concurrent commands on
/// a single connection).
/// </summary>
public interface IUnitOfWork : IAsyncDisposable
{
    DbConnection Connection { get; }
    DbTransaction? Transaction { get; }

    Task BeginAsync(CancellationToken ct);
    Task CommitAsync(CancellationToken ct);
    Task RollbackAsync(CancellationToken ct);
}
