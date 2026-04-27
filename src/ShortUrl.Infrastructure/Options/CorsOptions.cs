namespace ShortUrl.Infrastructure.Options;

/// <summary>
/// CORS configuration (P3-Sec-04).
///
/// The service exposes two CORS policies:
/// 1. <b>Public</b> — anonymous browser API (anyone may call it). Uses
///    <c>AllowAnyOrigin</c> + <c>DisallowCredentials</c>; CSRF is irrelevant
///    because we don't use cookies on these paths.
/// 2. <b>OAuthCallback</b> — only the OAuth round-trip needs cookie-bearing
///    cross-origin requests. Locked to specific origins via
///    <see cref="OAuthCallbackOrigins"/>.
/// </summary>
public sealed class CorsOptions
{
    public const string Section = "Cors";

    /// <summary>If true, the public policy uses <c>AllowAnyOrigin</c>. Defaults to true (demo).</summary>
    public bool PublicAllowAnyOrigin { get; set; } = true;

    /// <summary>Specific origins for the OAuth callback policy. Empty disables that policy.</summary>
    public string[] OAuthCallbackOrigins { get; set; } = Array.Empty<string>();
}
