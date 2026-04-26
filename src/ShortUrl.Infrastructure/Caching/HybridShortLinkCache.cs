using System.Text.Json;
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
///
/// On any Redis exception we open a cooldown window
/// (<see cref="CacheOptions.RedisFailureCooldown"/>) — during the window we
/// skip Redis entirely so a flapping cache doesn't add latency to every
/// request.
/// </summary>
public sealed class HybridShortLinkCache : IShortLinkCache
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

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

    public async Task<CachedShortLink?> GetAsync(string code, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrEmpty(code);
        ct.ThrowIfCancellationRequested();

        var key = CacheKeys.ShortLink(code);

        if (_memory.TryGetValue<CachedShortLink>(key, out var hit) && hit is not null)
        {
            return hit;
        }

        if (!RedisUsable) return null;

        try
        {
            var redisValue = await _redis.GetDatabase().StringGetAsync(key).ConfigureAwait(false);
            if (redisValue.IsNullOrEmpty) return null;

            var snapshot = JsonSerializer.Deserialize<CachedShortLink>(redisValue.ToString(), Json);
            if (snapshot is null) return null;

            _memory.Set(key, snapshot, _opts.MemoryTtl);
            return snapshot;
        }
        catch (RedisException ex)
        {
            EnterCooldown(ex);
            return null;
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Discarding malformed Redis cache entry for {Code}.", code);
            return null;
        }
    }

    public async Task SetAsync(string code, CachedShortLink link, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrEmpty(code);
        ArgumentNullException.ThrowIfNull(link);
        ct.ThrowIfCancellationRequested();

        var key = CacheKeys.ShortLink(code);
        _memory.Set(key, link, _opts.MemoryTtl);

        if (!RedisUsable) return;

        try
        {
            var payload = JsonSerializer.Serialize(link, Json);
            await _redis.GetDatabase()
                .StringSetAsync(key, payload, _opts.RedisTtl)
                .ConfigureAwait(false);
        }
        catch (RedisException ex)
        {
            EnterCooldown(ex);
        }
    }

    public async Task RemoveAsync(string code, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrEmpty(code);
        ct.ThrowIfCancellationRequested();

        var key = CacheKeys.ShortLink(code);
        _memory.Remove(key);

        if (!RedisUsable) return;

        try
        {
            await _redis.GetDatabase().KeyDeleteAsync(key).ConfigureAwait(false);
        }
        catch (RedisException ex)
        {
            EnterCooldown(ex);
        }
    }

    private void EnterCooldown(Exception ex)
    {
        _redisCooldownUntil = _clock.UtcNow.Add(_opts.RedisFailureCooldown);
        _logger.LogWarning(ex,
            "Redis failure; entering cooldown for {Cooldown}. Cache degraded to memory-only.",
            _opts.RedisFailureCooldown);
    }
}
