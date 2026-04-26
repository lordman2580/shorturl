using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShortUrl.Application.Abstractions.RateLimiting;
using ShortUrl.Domain.Enums;
using ShortUrl.Infrastructure.Options;
using StackExchange.Redis;

namespace ShortUrl.Infrastructure.RateLimiting;

/// <summary>
/// Single rate-limiter implementation. State lives in Redis so multiple
/// API instances stay consistent. Admin bypasses (no key written).
/// Uses an atomic Lua script (INCR + EXPIRE-on-first) — see plan §5.6.
/// </summary>
public sealed class RedisCreateShortLinkRateLimiter : ICreateShortLinkRateLimiter
{
    private readonly IConnectionMultiplexer _redis;
    private readonly RateLimitOptions _opts;
    private readonly ILogger<RedisCreateShortLinkRateLimiter> _logger;

    public RedisCreateShortLinkRateLimiter(
        IConnectionMultiplexer redis,
        IOptions<RateLimitOptions> opts,
        ILogger<RedisCreateShortLinkRateLimiter> logger)
    {
        _redis = redis;
        _opts = opts.Value;
        _logger = logger;
    }

    public Task<RateLimitResult> CheckAndConsumeAsync(
        Guid? userId,
        UserRole? role,
        string? clientIp,
        CancellationToken ct)
        => throw new NotImplementedException("P1");
}
