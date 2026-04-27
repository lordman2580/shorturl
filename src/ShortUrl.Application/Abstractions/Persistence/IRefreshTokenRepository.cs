using ShortUrl.Domain.Entities;

namespace ShortUrl.Application.Abstractions.Persistence;

/// <summary>
/// Refresh tokens (P3-Sec-09). The repository never exposes the plaintext after
/// issuance — <see cref="IssueAsync"/> is the only path that returns it.
/// Rotation: <see cref="ValidateAndRotateAsync"/> revokes the consumed token
/// and issues a fresh one in the same transaction so a stolen token can be
/// used at most once.
/// </summary>
public interface IRefreshTokenRepository
{
    /// <summary>
    /// Issue a new refresh token. Lifetime is read from infrastructure-side config
    /// (Auth:RefreshTokenLifetimeSeconds) so callers don't need to know about it.
    /// The plaintext is the only secret material — we store SHA-256. Caller must
    /// return the plaintext to the client and not log/persist it.
    /// </summary>
    Task<IssuedRefreshToken> IssueAsync(Guid userId, CancellationToken ct);

    /// <summary>
    /// Validate <paramref name="plainToken"/> and rotate it: success path returns
    /// the user and a fresh refresh token (revoking the old one). Failure paths:
    /// - unknown / expired token → null
    /// - already-revoked token → null AND revokes ALL refresh tokens for the
    ///   user (replay attack defence — probably the original holder is compromised).
    /// </summary>
    Task<RefreshRotationResult?> ValidateAndRotateAsync(string plainToken, CancellationToken ct);

    /// <summary>Mark a single token as revoked (logout-this-device).</summary>
    Task<bool> RevokeAsync(string plainToken, CancellationToken ct);

    /// <summary>Mark all of a user's refresh tokens as revoked (logout-everywhere / breach response).</summary>
    Task<int> RevokeAllForUserAsync(Guid userId, CancellationToken ct);
}

public sealed record IssuedRefreshToken(string PlainToken, DateTimeOffset ExpiresAt);

public sealed record RefreshRotationResult(User User, IssuedRefreshToken NewToken);
