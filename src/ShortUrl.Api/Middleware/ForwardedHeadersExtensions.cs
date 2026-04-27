using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;
using ShortUrl.Infrastructure.Options;

namespace ShortUrl.Api.Middleware;

/// <summary>
/// Wires <c>UseForwardedHeaders</c> (P3-Sec-02) so requests proxied through
/// Cloudflare Workers carry the real client IP / Host into ASP.NET Core.
///
/// `KnownNetworks` is restricted to the configured CF egress CIDRs — without
/// this, an attacker could spoof <c>X-Forwarded-For</c> to bypass the IP rate
/// limiter or <c>X-Forwarded-Host</c> to mint phishing short URLs.
///
/// CIDR ranges come from <c>ForwardedHeaders:KnownNetworksV4/V6</c> config,
/// which the bicep template populates from the <c>cfIpRangesV4</c>/<c>V6</c>
/// parameters at deploy time.
///
/// In Development we skip the middleware entirely — local <c>dotnet run</c>
/// has no proxy, and registering with empty KnownNetworks would silently
/// refuse to honour any X-Forwarded-* header (default policy).
/// </summary>
public static class ForwardedHeadersExtensions
{
    public static IServiceCollection AddForwardedHeadersIfNeeded(
        this IServiceCollection services,
        IConfiguration config,
        IHostEnvironment env)
    {
        if (env.IsDevelopment())
        {
            return services;
        }

        var proxy = config.GetSection(ProxyOptions.Section).Get<ProxyOptions>() ?? new ProxyOptions();

        services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders =
                ForwardedHeaders.XForwardedFor |
                ForwardedHeaders.XForwardedHost |
                ForwardedHeaders.XForwardedProto;

            // Empty by default → defaults retain only loopback. KnownProxies/Networks
            // *must* be populated in Production (bicep injects them). We fail closed
            // by NOT clearing them automatically; the default safer than wide-open.
            o.KnownNetworks.Clear();
            o.KnownProxies.Clear();

            foreach (var cidr in SplitCidrs(proxy.KnownNetworksV4))
            {
                if (TryParseV4Cidr(cidr, out var network))
                {
                    o.KnownNetworks.Add(network);
                }
            }
            foreach (var cidr in SplitCidrs(proxy.KnownNetworksV6))
            {
                if (TryParseV6Cidr(cidr, out var network))
                {
                    o.KnownNetworks.Add(network);
                }
            }
        });

        return services;
    }

    private static string[] SplitCidrs(string raw) =>
        string.IsNullOrWhiteSpace(raw)
            ? Array.Empty<string>()
            : raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    // Use the AspNetCore HttpOverrides type — ForwardedHeadersOptions.KnownNetworks expects it.
    // System.Net.IPNetwork has the same shape but is a different type since .NET 8.
    private static bool TryParseV4Cidr(string cidr, out Microsoft.AspNetCore.HttpOverrides.IPNetwork network)
    {
        network = default!;
        var parts = cidr.Split('/');
        if (parts.Length != 2) return false;
        if (!IPAddress.TryParse(parts[0], out var ip)) return false;
        if (!int.TryParse(parts[1], out var prefix)) return false;
        if (ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork) return false;
        if (prefix is < 0 or > 32) return false;
        network = new Microsoft.AspNetCore.HttpOverrides.IPNetwork(ip, prefix);
        return true;
    }

    private static bool TryParseV6Cidr(string cidr, out Microsoft.AspNetCore.HttpOverrides.IPNetwork network)
    {
        network = default!;
        var parts = cidr.Split('/');
        if (parts.Length != 2) return false;
        if (!IPAddress.TryParse(parts[0], out var ip)) return false;
        if (!int.TryParse(parts[1], out var prefix)) return false;
        if (ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetworkV6) return false;
        if (prefix is < 0 or > 128) return false;
        network = new Microsoft.AspNetCore.HttpOverrides.IPNetwork(ip, prefix);
        return true;
    }
}
