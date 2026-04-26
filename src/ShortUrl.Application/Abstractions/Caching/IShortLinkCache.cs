namespace ShortUrl.Application.Abstractions.Caching;

/// <summary>Snapshot of the bits we need on the redirect hot-path.</summary>
public sealed record CachedShortLink(Guid Id, string OriginalUrl);

/// <summary>
/// Hybrid (L1 IMemoryCache + L2 Redis) cache for short_code → link snapshot.
/// Implementation MUST be a single class — see HybridShortLinkCache.
/// We cache the FK <see cref="CachedShortLink.Id"/> alongside the URL so a
/// cache hit can still enqueue a click event without re-reading the DB.
/// </summary>
public interface IShortLinkCache
{
    Task<CachedShortLink?> GetAsync(string code, CancellationToken ct);
    Task SetAsync(string code, CachedShortLink link, CancellationToken ct);
    Task RemoveAsync(string code, CancellationToken ct);
}
