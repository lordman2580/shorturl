using System.ComponentModel.DataAnnotations;

namespace ShortUrl.Infrastructure.Options;

public sealed class AuthOptions
{
    public const string Section = "Auth";

    [Required] public string Issuer { get; init; } = "shorturl-api";
    [Required] public string Audience { get; init; } = "shorturl-web";

    /// <summary>Base64-encoded HMAC SHA-256 signing key (>= 32 bytes).</summary>
    [Required] public string SigningKey { get; init; } = SecretsOptions.PlaceholderToken;

    [Required] public string GoogleClientId { get; init; } = SecretsOptions.PlaceholderToken;
    [Required] public string GoogleClientSecret { get; init; } = SecretsOptions.PlaceholderToken;

    [Range(60, 86_400)] public int AccessTokenLifetimeSeconds { get; init; } = 3600;

    /// <summary>Refresh token lifetime (P3-Sec-09). Default 30 days.</summary>
    [Range(60, 31_536_000)] public int RefreshTokenLifetimeSeconds { get; init; } = 30 * 24 * 60 * 60;

    /// <summary>
    /// Shared secret that CF Workers gateway injects as the <c>X-Gateway-Secret</c>
    /// header. Origin rejects requests without it (P3-Sec-01) so direct origin-URL
    /// traffic cannot bypass the edge. Empty disables the check (dev / pre-deploy).
    /// Uses <c>set</c> (not <c>init</c>) so test factories can inject via PostConfigure.
    /// </summary>
    public string GatewaySecret { get; set; } = string.Empty;

    /// <summary>
    /// When true, <c>POST /auth/dev/sign-in</c> stays available outside the
    /// Development environment (otherwise it 404s). Production deploys flip this
    /// on so the seeded demo user (`subject="demo"`) can sign in via the frontend
    /// demo button without going through real OAuth. <c>set</c> (not <c>init</c>)
    /// for test factory PostConfigure parity with <see cref="GatewaySecret"/>.
    /// </summary>
    public bool AllowDevSignIn { get; set; }
}

/// <summary>
/// Options for ASP.NET Core's <c>UseForwardedHeaders</c> (P3-Sec-02).
///
/// Without this, requests proxied through CF/CDN show the proxy's egress IP as
/// <c>RemoteIpAddress</c>; the global IP rate limiter then applies a single quota
/// to all traffic and short-URL responses contain the origin FQDN instead of the
/// real public domain.
///
/// `KnownNetworksV4` / `KnownNetworksV6` MUST be populated in Production (CF IP
/// ranges from <see href="https://www.cloudflare.com/ips-v4/"/>). Empty in dev.
/// </summary>
public sealed class ProxyOptions
{
    public const string Section = "ForwardedHeaders";

    /// <summary>Comma-separated CIDR ranges trusted as proxies (IPv4).</summary>
    public string KnownNetworksV4 { get; set; } = string.Empty;

    /// <summary>Comma-separated CIDR ranges trusted as proxies (IPv6).</summary>
    public string KnownNetworksV6 { get; set; } = string.Empty;
}

