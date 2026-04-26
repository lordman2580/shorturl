namespace ShortUrl.Infrastructure.Options;

public sealed class CacheOptions
{
    public const string Section = "Cache";

    public bool UseRedis { get; init; } = true;
    public TimeSpan MemoryTtl { get; init; } = TimeSpan.FromMinutes(5);
    public TimeSpan RedisTtl { get; init; } = TimeSpan.FromDays(1);
    public TimeSpan RedisFailureCooldown { get; init; } = TimeSpan.FromSeconds(30);
}
