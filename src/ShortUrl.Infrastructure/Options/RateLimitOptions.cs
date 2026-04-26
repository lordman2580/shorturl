namespace ShortUrl.Infrastructure.Options;

public sealed class RateLimitOptions
{
    public const string Section = "RateLimit";

    public CreateShortLinkRateLimit CreateShortLink { get; init; } = new();

    /// <summary>
    /// Global per-IP fixed-window guard. Applied via ASP.NET Core's built-in
    /// <c>AddRateLimiter</c> in front of every endpoint. This is the
    /// abuse-protection layer; the role-based <see cref="CreateShortLink"/>
    /// limiter sits inside as the per-feature quota.
    /// </summary>
    public GlobalIpRateLimit GlobalIp { get; init; } = new();
}

public sealed class GlobalIpRateLimit
{
    public bool Enabled { get; init; } = true;

    /// <summary>Window in seconds (default 60).</summary>
    public int WindowSeconds { get; init; } = 60;

    /// <summary>Max requests per window per IP (default 100).</summary>
    public int PermitLimit { get; init; } = 100;

    /// <summary>Queue depth (extra requests held briefly when bucket fills).</summary>
    public int QueueLimit { get; init; }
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
