using Dapper;
using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Domain.Constants;
using ShortUrl.Domain.Entities;
using ShortUrl.Domain.Enums;

namespace ShortUrl.Infrastructure.Persistence.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly IUnitOfWork _uow;

    public UserRepository(IUnitOfWork uow)
    {
        _uow = uow;
    }

    private const string SelectColumns = """
        id          AS Id,
        provider    AS Provider,
        subject     AS Subject,
        email       AS Email,
        role_id     AS RoleId,
        created_at  AS CreatedAt
        """;

    /// <summary>
    /// Idempotent upsert keyed by (provider, subject). Existing users are
    /// returned untouched — never re-assigned a role (so an Admin promoted
    /// in DB is not silently demoted on next OAuth sign-in).
    /// </summary>
    public async Task<User> UpsertAsync(string provider, string subject, string? email, UserRole defaultRole, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrEmpty(provider);
        ArgumentException.ThrowIfNullOrEmpty(subject);

        await _uow.EnsureConnectionAsync(ct).ConfigureAwait(false);

        const string sql = $"""
            INSERT INTO users (provider, subject, email, role_id)
            VALUES (@provider, @subject, @email, @roleId)
            ON CONFLICT (provider, subject) DO UPDATE
                SET email = COALESCE(EXCLUDED.email, users.email)
            RETURNING {SelectColumns}
            """;
        var cmd = new CommandDefinition(sql,
            new { provider, subject, email, roleId = RoleConstants.IdOf(defaultRole) },
            transaction: _uow.Transaction,
            cancellationToken: ct);
        return await _uow.Connection.QuerySingleAsync<User>(cmd).ConfigureAwait(false);
    }

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        await _uow.EnsureConnectionAsync(ct).ConfigureAwait(false);
        const string sql = $"SELECT {SelectColumns} FROM users WHERE id = @id";
        var cmd = new CommandDefinition(sql, new { id },
            transaction: _uow.Transaction, cancellationToken: ct);
        return await _uow.Connection.QuerySingleOrDefaultAsync<User>(cmd).ConfigureAwait(false);
    }
}
