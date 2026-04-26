using System.Data.Common;
using ShortUrl.Application.Abstractions.Persistence;

namespace ShortUrl.Infrastructure.Persistence;

/// <summary>
/// Lazy-opens a single Npgsql connection, optional ambient transaction.
/// Repositories take Connection / Transaction from this instance — never
/// create their own — so concurrent commands on one connection are
/// avoided (Npgsql constraint).
/// </summary>
public sealed class DapperUnitOfWork : IUnitOfWork
{
    private readonly IDbConnectionFactory _factory;
    private DbConnection? _connection;
    private DbTransaction? _transaction;
    private bool _disposed;

    public DapperUnitOfWork(IDbConnectionFactory factory)
    {
        _factory = factory;
    }

    public DbConnection Connection
    {
        get
        {
            EnsureNotDisposed();
            if (_connection is null)
            {
                throw new InvalidOperationException(
                    "Connection has not been initialized. Call BeginAsync (or InitAsync) first.");
            }
            return _connection;
        }
    }

    public DbTransaction? Transaction => _transaction;

    public async Task EnsureConnectionAsync(CancellationToken ct)
    {
        EnsureNotDisposed();
        _connection ??= await _factory.CreateOpenConnectionAsync(ct).ConfigureAwait(false);
    }

    public async Task BeginAsync(CancellationToken ct)
    {
        EnsureNotDisposed();
        _connection ??= await _factory.CreateOpenConnectionAsync(ct).ConfigureAwait(false);
        if (_transaction is not null)
        {
            throw new InvalidOperationException("Transaction already started.");
        }
        _transaction = await _connection.BeginTransactionAsync(ct).ConfigureAwait(false);
    }

    public async Task CommitAsync(CancellationToken ct)
    {
        EnsureNotDisposed();
        if (_transaction is null)
        {
            throw new InvalidOperationException("No active transaction.");
        }
        await _transaction.CommitAsync(ct).ConfigureAwait(false);
        await _transaction.DisposeAsync().ConfigureAwait(false);
        _transaction = null;
    }

    public async Task RollbackAsync(CancellationToken ct)
    {
        EnsureNotDisposed();
        if (_transaction is null) return;
        await _transaction.RollbackAsync(ct).ConfigureAwait(false);
        await _transaction.DisposeAsync().ConfigureAwait(false);
        _transaction = null;
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        if (_transaction is not null)
        {
            await _transaction.DisposeAsync().ConfigureAwait(false);
            _transaction = null;
        }
        if (_connection is not null)
        {
            await _connection.DisposeAsync().ConfigureAwait(false);
            _connection = null;
        }
    }

    private void EnsureNotDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, nameof(DapperUnitOfWork));
    }
}
