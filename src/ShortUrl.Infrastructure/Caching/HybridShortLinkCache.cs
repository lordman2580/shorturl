using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShortUrl.Application.Abstractions.Caching;
using ShortUrl.Application.Abstractions.Time;
using ShortUrl.Infrastructure.Options;
using StackExchange.Redis;

namespace ShortUrl.Infrastructure.Caching;

/// <summary>
/// Single-class hybrid cache. L1 = in-process IMemoryCache, L2 = Redis.
/// Branches on a runtime <see cref="RedisUsable"/> flag so a Redis outage
/// silently degrades to memory-only without throwing to the caller.
/// </summary>
public sealed class HybridShortLinkCache : IShortLinkCache
{
    private readonly IMemoryCache _memory;
    private readonly IConnectionMultiplexer _redis;
    private readonly IDateTimeProvider _clock;
    private readonly ILogger<HybridShortLinkCache> _logger;
    private readonly CacheOptions _opts;

    private DateTimeOffset _redisCooldownUntil = DateTimeOffset.MinValue;

    public HybridShortLinkCache(
        IMemoryCache memory,
        IConnectionMultiplexer redis,
        IDateTimeProvider clock,
        IOptions<CacheOptions> opts,
        ILogger<HybridShortLinkCache> logger)
    {
        _memory = memory;
        _redis = redis;
        _clock = clock;
        _opts = opts.Value;
        _logger = logger;
    }

    private bool RedisUsable
        => _opts.UseRedis
           && _redis.IsConnected
           && _clock.UtcNow >= _redisCooldownUntil;

    public Task<string?> GetAsync(string code, CancellationToken ct)
        => throw new NotImplementedException("P1");

    public Task SetAsync(string code, string originalUrl, CancellationToken ct)
        => throw new NotImplementedException("P1");

    public Task RemoveAsync(string code, CancellationToken ct)
        => throw new NotImplementedException("P1");
}
