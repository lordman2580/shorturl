using System.Security.Cryptography;
using Dapper;
using Microsoft.Extensions.Options;
using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Domain.Entities;
using ShortUrl.Domain.Enums;
using ShortUrl.Infrastructure.Options;

namespace ShortUrl.Infrastructure.Persistence.Repositories;

/// <summary>
/// Postgres-backed refresh token store (P3-Sec-09). Never persists plaintext —
/// hashes with SHA-256 (refresh tokens are 32-byte random blobs, so SHA-256
/// of the base64url plaintext is sufficient; no need for password-style KDF).
/// </summary>
public sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly IUnitOfWork _uow;
    private readonly IOptionsMonitor<AuthOptions> _authOptions;

    public RefreshTokenRepository(IUnitOfWork uow, IOptionsMonitor<AuthOptions> authOptions)
    {
        _uow = uow;
        _authOptions = authOptions;
    }

    private TimeSpan Lifetime => TimeSpan.FromSeconds(_authOptions.CurrentValue.RefreshTokenLifetimeSeconds);

    public async Task<IssuedRefreshToken> IssueAsync(Guid userId, CancellationToken ct)
    {
        await _uow.EnsureConnectionAsync(ct).ConfigureAwait(false);

        var plain = GeneratePlainToken();
        var hash = HashToken(plain);
        var expiresAt = DateTimeOffset.UtcNow.Add(Lifetime);

        const string sql = """
            INSERT INTO refresh_tokens (user_id, token_hash, expires_at)
            VALUES (@userId, @hash, @expiresAt)
            """;
        await _uow.Connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { userId, hash, expiresAt = expiresAt.UtcDateTime },
            transaction: _uow.Transaction,
            cancellationToken: ct)).ConfigureAwait(false);

        return new IssuedRefreshToken(plain, expiresAt);
    }

    public async Task<RefreshRotationResult?> ValidateAndRotateAsync(string plainToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(plainToken)) return null;

        await _uow.EnsureConnectionAsync(ct).ConfigureAwait(false);
        var hash = HashToken(plainToken);

        // 1. Look up the row by hash.
        const string lookup = """
            SELECT id          AS Id,
                   user_id     AS UserId,
                   issued_at   AS IssuedAt,
                   expires_at  AS ExpiresAt,
                   revoked_at  AS RevokedAt
            FROM refresh_tokens
            WHERE token_hash = @hash
            """;
        var row = await _uow.Connection.QuerySingleOrDefaultAsync<RefreshRow?>(new CommandDefinition(
            lookup,
            new { hash },
            transaction: _uow.Transaction,
            cancellationToken: ct)).ConfigureAwait(false);

        if (row is null) return null;
        if (row.ExpiresAt <= DateTime.UtcNow) return null;

        // 2. If already revoked, this is a replay — nuke all of this user's tokens.
        if (row.RevokedAt is not null)
        {
            await RevokeAllForUserAsync(row.UserId, ct).ConfigureAwait(false);
            return null;
        }

        // 3. Mark consumed + issue fresh one. Atomicity matters when the caller
        //    runs inside a UoW; without one we still benefit from row-level
        //    serialisation on the unique token_hash.
        const string revoke = """
            UPDATE refresh_tokens
            SET revoked_at = now()
            WHERE id = @id AND revoked_at IS NULL
            """;
        var revoked = await _uow.Connection.ExecuteAsync(new CommandDefinition(
            revoke,
            new { id = row.Id },
            transaction: _uow.Transaction,
            cancellationToken: ct)).ConfigureAwait(false);

        if (revoked == 0)
        {
            // Race: someone else just consumed it. Treat as replay.
            await RevokeAllForUserAsync(row.UserId, ct).ConfigureAwait(false);
            return null;
        }

        // 4. Look up the user (so caller can re-sign a JWT with current role).
        const string userSql = """
            SELECT id AS Id, provider AS Provider, subject AS Subject,
                   email AS Email, role_id AS RoleId, created_at AS CreatedAt
            FROM users WHERE id = @userId
            """;
        var user = await _uow.Connection.QuerySingleOrDefaultAsync<User?>(new CommandDefinition(
            userSql,
            new { userId = row.UserId },
            transaction: _uow.Transaction,
            cancellationToken: ct)).ConfigureAwait(false);
        if (user is null) return null;

        // 5. Issue the replacement.
        var newToken = await IssueAsync(row.UserId, ct).ConfigureAwait(false);
        return new RefreshRotationResult(user, newToken);
    }

    public async Task<bool> RevokeAsync(string plainToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(plainToken)) return false;

        await _uow.EnsureConnectionAsync(ct).ConfigureAwait(false);
        var hash = HashToken(plainToken);

        const string sql = """
            UPDATE refresh_tokens
            SET revoked_at = now()
            WHERE token_hash = @hash AND revoked_at IS NULL
            """;
        var rows = await _uow.Connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { hash },
            transaction: _uow.Transaction,
            cancellationToken: ct)).ConfigureAwait(false);
        return rows > 0;
    }

    public async Task<int> RevokeAllForUserAsync(Guid userId, CancellationToken ct)
    {
        await _uow.EnsureConnectionAsync(ct).ConfigureAwait(false);
        const string sql = """
            UPDATE refresh_tokens
            SET revoked_at = now()
            WHERE user_id = @userId AND revoked_at IS NULL
            """;
        return await _uow.Connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { userId },
            transaction: _uow.Transaction,
            cancellationToken: ct)).ConfigureAwait(false);
    }

    private static string GeneratePlainToken()
    {
        // 32 bytes ≈ 256 bits of entropy.  Base64Url so it's URL-safe in JSON
        // bodies and curl examples.
        Span<byte> bytes = stackalloc byte[32];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    private static string HashToken(string plain)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(plain);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }

    private sealed record RefreshRow(Guid Id, Guid UserId, DateTime IssuedAt, DateTime ExpiresAt, DateTime? RevokedAt);
}
