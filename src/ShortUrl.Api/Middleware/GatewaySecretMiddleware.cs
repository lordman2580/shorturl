using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using ShortUrl.Infrastructure.Options;

namespace ShortUrl.Api.Middleware;

/// <summary>
/// Validates the <c>X-Gateway-Secret</c> header (P3-Sec-01). Requests that
/// don't carry the configured secret are rejected with 403 — this stops
/// attackers from bypassing CF Workers gateway by hitting the origin
/// directly via its public Azure FQDN.
///
/// Bypass:
/// - <c>Auth:GatewaySecret</c> empty → check disabled. Use this as the
///   off-switch for local <c>dotnet run</c> (no gateway in front) and
///   for pre-deploy testing. <c>appsettings.json</c> ships with empty
///   secret; bicep injects the real value at deploy time.
/// - <c>/health/live</c> and <c>/health/ready</c> → bypass so Azure
///   Container Apps health probes (which don't carry the header) work.
///
/// Comparison uses <see cref="CryptographicOperations.FixedTimeEquals"/>
/// to defend against timing attacks (an attacker measuring response
/// latency can't infer the secret byte-by-byte).
/// </summary>
public sealed class GatewaySecretMiddleware
{
    private const string HeaderName = "X-Gateway-Secret";
    private static readonly string[] BypassPaths = { "/health", "/health/live", "/health/ready" };

    private readonly RequestDelegate _next;
    private readonly IOptionsMonitor<AuthOptions> _options;

    public GatewaySecretMiddleware(
        RequestDelegate next,
        IOptionsMonitor<AuthOptions> options)
    {
        _next = next;
        _options = options;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var expected = _options.CurrentValue.GatewaySecret;
        if (string.IsNullOrEmpty(expected))
        {
            // No secret configured → check disabled (dev / pre-rollout).
            await _next(context).ConfigureAwait(false);
            return;
        }

        if (IsBypassPath(context.Request.Path.Value))
        {
            await _next(context).ConfigureAwait(false);
            return;
        }

        if (!context.Request.Headers.TryGetValue(HeaderName, out var actual)
            || actual.Count == 0
            || string.IsNullOrEmpty(actual[0]))
        {
            await Reject(context, "Missing gateway secret.").ConfigureAwait(false);
            return;
        }

        if (!FixedTimeEqualsString(actual[0]!, expected))
        {
            await Reject(context, "Invalid gateway secret.").ConfigureAwait(false);
            return;
        }

        await _next(context).ConfigureAwait(false);
    }

    private static bool IsBypassPath(string? path)
    {
        if (path is null) return false;
        for (var i = 0; i < BypassPaths.Length; i++)
        {
            if (string.Equals(path, BypassPaths[i], StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private static bool FixedTimeEqualsString(string a, string b)
    {
        var aBytes = Encoding.UTF8.GetBytes(a);
        var bBytes = Encoding.UTF8.GetBytes(b);
        // FixedTimeEquals requires equal-length spans. Pad shorter to longer
        // and run the compare anyway — a length mismatch is a guaranteed false
        // but we still pay full compare cost to avoid timing leak on length.
        if (aBytes.Length != bBytes.Length)
        {
            // Run a no-op compare to keep timing roughly constant, then fail.
            var dummy = new byte[Math.Max(aBytes.Length, bBytes.Length)];
            CryptographicOperations.FixedTimeEquals(dummy, dummy);
            return false;
        }
        return CryptographicOperations.FixedTimeEquals(aBytes, bBytes);
    }

    private static Task Reject(HttpContext context, string detail)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        context.Response.ContentType = "application/problem+json";
        return context.Response.WriteAsync(
            "{\"type\":\"https://tools.ietf.org/html/rfc7231#section-6.5.3\"," +
            "\"title\":\"Forbidden\"," +
            "\"status\":403," +
            $"\"detail\":\"{detail}\"}}",
            context.RequestAborted);
    }
}
