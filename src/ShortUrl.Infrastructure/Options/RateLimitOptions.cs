namespace ShortUrl.Infrastructure.Options;

public sealed class RateLimitOptions
{
    public const string Section = "RateLimit";

    public CreateShortLinkRateLimit CreateShortLink { get; init; } = new();

    /// <summary>
    /// Global per-IP token-bucket guard. Applied via ASP.NET Core's built-in
    /// <c>AddRateLimiter</c> in front of every endpoint as the strict abuse-protection
    /// layer (default 30s / 1 request — see <see cref="GlobalIpRateLimit"/>). The
    /// role-based <see cref="CreateShortLink"/> limiter sits inside as the
    /// per-feature quota.
    /// </summary>
    public GlobalIpRateLimit GlobalIp { get; init; } = new();
}

/// <summary>
/// Strict global rate limit. Token bucket (NOT fixed window) so the
/// 30s replenishment period is rigidly enforced — a fixed window
/// would allow 2 requests inside 1s at the window boundary, violating
/// the "every request must be ≥30s apart" intent.
///
/// All IPs share the same algorithm; <see cref="BypassPaths"/> exempts
/// liveness / readiness probes (otherwise Azure Container Apps health
/// probes would trip the limit and force restart loops).
/// </summary>
public sealed class GlobalIpRateLimit
{
    public bool Enabled { get; set; } = true;

    /// <summary>Token bucket capacity (default 1 = same as TokensPerPeriod).</summary>
    public int TokenLimit { get; set; } = 1;

    /// <summary>Tokens added each <see cref="ReplenishmentPeriodSeconds"/>.</summary>
    public int TokensPerPeriod { get; set; } = 1;

    /// <summary>Replenishment period in seconds (default 30 — strict).</summary>
    public int ReplenishmentPeriodSeconds { get; set; } = 30;

    /// <summary>Queue depth (extra requests held when bucket empty). 0 = no queue, immediate 429.</summary>
    public int QueueLimit { get; set; }

    /// <summary>
    /// Paths that bypass the limiter entirely.
    /// - Entries ending with <c>/</c> are PREFIX matches (e.g. <c>/auth/</c> covers all <c>/auth/*</c>).
    /// - Other entries are exact matches.
    ///
    /// Defaults cover Azure Container Apps health probes plus the auth flows
    /// (sign-in, refresh, logout, OAuth callback) — those have their own
    /// security guards (token rotation, replay detection, OAuth state) and
    /// don't fit the strict 30s/1 abuse model intended for <c>/api/links</c>.
    /// </summary>
    public string[] BypassPaths { get; set; } = ["/health/live", "/health/ready", "/auth/"];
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
