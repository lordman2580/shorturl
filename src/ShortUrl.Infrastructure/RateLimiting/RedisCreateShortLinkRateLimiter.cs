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
///
/// Atomic INCR + first-call EXPIRE via Lua — without the script we'd race
/// between the two commands and a crash mid-pair would leave a key with no
/// TTL (would hold the limit forever).
///
/// Returns <c>(true, null)</c> when allowed and <c>(false, retryAfter)</c>
/// when over quota — caller emits 429 + Retry-After header.
/// </summary>
public sealed class RedisCreateShortLinkRateLimiter : ICreateShortLinkRateLimiter
{
    private readonly IConnectionMultiplexer _redis;
    private readonly RateLimitOptions _opts;
    private readonly ILogger<RedisCreateShortLinkRateLimiter> _logger;

    private const string IncrExpireScript = """
        local n = redis.call('INCR', KEYS[1])
        if n == 1 then
            redis.call('EXPIRE', KEYS[1], ARGV[1])
        end
        local ttl = redis.call('TTL', KEYS[1])
        return {n, ttl}
        """;

    public RedisCreateShortLinkRateLimiter(
        IConnectionMultiplexer redis,
        IOptions<RateLimitOptions> opts,
        ILogger<RedisCreateShortLinkRateLimiter> logger)
    {
        _redis = redis;
        _opts = opts.Value;
        _logger = logger;
    }

    public async Task<RateLimitResult> CheckAndConsumeAsync(
        Guid? userId,
        UserRole? role,
        string? clientIp,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        // Admin bypass — never touch Redis.
        if (role == UserRole.Admin)
        {
            return new RateLimitResult(Allowed: true, RetryAfter: null);
        }

        var (bucket, partitionKey) = ResolveBucket(userId, role, clientIp);
        if (bucket.IsUnlimited)
        {
            return new RateLimitResult(Allowed: true, RetryAfter: null);
        }
        if (string.IsNullOrEmpty(partitionKey))
        {
            // No identity at all — fail closed (treat as anonymous would be, but no IP).
            return new RateLimitResult(Allowed: false, RetryAfter: TimeSpan.FromSeconds(bucket.WindowSeconds));
        }

        var key = $"ratelimit:create:{partitionKey}";

        try
        {
            var db = _redis.GetDatabase();
            var raw = await db.ScriptEvaluateAsync(
                IncrExpireScript,
                new RedisKey[] { key },
                new RedisValue[] { bucket.WindowSeconds }).ConfigureAwait(false);

            var arr = (RedisResult[])raw!;
            var count = (long)arr[0];
            var ttl = (long)arr[1];

            if (count <= bucket.Max)
            {
                return new RateLimitResult(Allowed: true, RetryAfter: null);
            }

            var retryAfter = ttl > 0
                ? TimeSpan.FromSeconds(ttl)
                : TimeSpan.FromSeconds(bucket.WindowSeconds);
            return new RateLimitResult(Allowed: false, RetryAfter: retryAfter);
        }
        catch (RedisException ex)
        {
            // Fail-open on Redis outage — better than locking everyone out (P3-Sec-06).
            // BeginScope with `RedisFailure=true` is captured by Serilog (via the
            // ASP.NET ILoggerFactory) as a structured property; the Seq alert rule
            // pages on sustained Redis errors. Runbook lives in docs/operations.md.
            using (_logger.BeginScope(new Dictionary<string, object> { ["RedisFailure"] = true }))
            {
                _logger.LogWarning(ex,
                    "Rate limiter Redis failure for key {Key}; failing open. " +
                    "If sustained, Seq alert fires on RedisFailure=true count > 5/5min.",
                    key);
            }
            return new RateLimitResult(Allowed: true, RetryAfter: null);
        }
    }

    private (RateLimitBucket Bucket, string PartitionKey) ResolveBucket(
        Guid? userId, UserRole? role, string? clientIp)
    {
        var cfg = _opts.CreateShortLink;
        return role switch
        {
            UserRole.PaidUser => (cfg.PaidUser, $"u:{userId?.ToString() ?? "anon"}"),
            UserRole.FreeUser => (cfg.FreeUser, $"u:{userId?.ToString() ?? "anon"}"),
            null => (cfg.Anonymous, $"ip:{clientIp ?? "unknown"}"),
            _ => (cfg.Anonymous, $"ip:{clientIp ?? "unknown"}")
        };
    }
}
