using Dapper;
using Npgsql;
using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Application.Common;
using ShortUrl.Domain.Entities;

namespace ShortUrl.Infrastructure.Persistence.Repositories;

public sealed class ShortLinkRepository : IShortLinkRepository
{
    private readonly IUnitOfWork _uow;

    public ShortLinkRepository(IUnitOfWork uow)
    {
        _uow = uow;
    }

    private const string SelectColumns = """
        id            AS Id,
        code          AS Code,
        original_url  AS OriginalUrl,
        owner_id      AS OwnerId,
        is_custom     AS IsCustom,
        expires_at    AS ExpiresAt,
        created_at    AS CreatedAt
        """;

    public async Task<ShortLink?> GetByCodeAsync(string code, CancellationToken ct)
    {
        await _uow.EnsureConnectionAsync(ct).ConfigureAwait(false);
        const string sql = $"SELECT {SelectColumns} FROM short_links WHERE code = @code";
        var cmd = new CommandDefinition(sql, new { code },
            transaction: _uow.Transaction, cancellationToken: ct);
        return await _uow.Connection.QuerySingleOrDefaultAsync<ShortLink>(cmd).ConfigureAwait(false);
    }

    public async Task AddAsync(ShortLink link, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(link);

        await _uow.EnsureConnectionAsync(ct).ConfigureAwait(false);
        const string sql = """
            INSERT INTO short_links (id, code, original_url, owner_id, is_custom, expires_at, created_at)
            VALUES (@Id, @Code, @OriginalUrl, @OwnerId, @IsCustom, @ExpiresAt, @CreatedAt)
            """;
        var cmd = new CommandDefinition(sql, link,
            transaction: _uow.Transaction, cancellationToken: ct);
        try
        {
            await _uow.Connection.ExecuteAsync(cmd).ConfigureAwait(false);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new DuplicateShortCodeException(link.Code, ex);
        }
    }

    public async Task<bool> DeleteAsync(string code, CancellationToken ct)
    {
        await _uow.EnsureConnectionAsync(ct).ConfigureAwait(false);
        const string sql = "DELETE FROM short_links WHERE code = @code";
        var cmd = new CommandDefinition(sql, new { code },
            transaction: _uow.Transaction, cancellationToken: ct);
        var rows = await _uow.Connection.ExecuteAsync(cmd).ConfigureAwait(false);
        return rows > 0;
    }

    public async Task<int> CountByOwnerAsync(Guid ownerId, CancellationToken ct)
    {
        await _uow.EnsureConnectionAsync(ct).ConfigureAwait(false);
        const string sql = "SELECT COUNT(*) FROM short_links WHERE owner_id = @ownerId";
        var cmd = new CommandDefinition(sql, new { ownerId },
            transaction: _uow.Transaction, cancellationToken: ct);
        return await _uow.Connection.ExecuteScalarAsync<int>(cmd).ConfigureAwait(false);
    }
}
