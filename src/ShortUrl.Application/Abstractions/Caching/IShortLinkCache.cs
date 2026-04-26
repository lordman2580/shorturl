namespace ShortUrl.Application.Abstractions.Caching;

/// <summary>
/// Hybrid (L1 IMemoryCache + L2 Redis) cache for short_code → original_url.
/// Implementation MUST be a single class — see HybridShortLinkCache.
/// </summary>
public interface IShortLinkCache
{
    Task<string?> GetAsync(string code, CancellationToken ct);
    Task SetAsync(string code, string originalUrl, CancellationToken ct);
    Task RemoveAsync(string code, CancellationToken ct);
}
