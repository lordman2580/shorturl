namespace ShortUrl.Infrastructure.Options;

public sealed class RateLimitOptions
{
    public const string Section = "RateLimit";

    public CreateShortLinkRateLimit CreateShortLink { get; init; } = new();
}

public sealed class CreateShortLinkRateLimit
{
    public RateLimitBucket Admin { get; init; } = new() { WindowSeconds = 0, Max = 0 };
    public RateLimitBucket PaidUser { get; init; } = new() { WindowSeconds = 300, Max = 1 };
    public RateLimitBucket FreeUser { get; init; } = new() { WindowSeconds = 3600, Max = 1 };
    public RateLimitBucket Anonymous { get; init; } = new() { WindowSeconds = 3600, Max = 1 };
}

public sealed class RateLimitBucket
{
    /// <summary>Window in seconds. 0 = unlimited.</summary>
    public int WindowSeconds { get; init; }

    /// <summary>Max calls per window. 0 = unlimited.</summary>
    public int Max { get; init; }

    public bool IsUnlimited => WindowSeconds <= 0 || Max <= 0;
}
