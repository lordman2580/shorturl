using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using ShortUrl.Api.Middleware;

namespace ShortUrl.Api.Tests.Integration;

/// <summary>
/// Verifies the ForwardedHeaders configuration (P3-Sec-02): KnownNetworks parsing
/// from CIDR strings, dev-mode skip.
///
/// We don't try to drive the actual middleware end-to-end via TestServer — that
/// requires faking <c>Connection.RemoteIpAddress</c> to be inside KnownNetworks,
/// which TestServer doesn't expose cleanly. Instead we validate that the bicep-
/// supplied CIDR string ends up in <see cref="ForwardedHeadersOptions.KnownNetworks"/>.
/// </summary>
public class ForwardedHeadersTests
{
    [Fact]
    public void Production_ParsesCfIpRanges_PopulatesKnownNetworks()
    {
        var services = new ServiceCollection();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ForwardedHeaders:KnownNetworksV4"] = "173.245.48.0/20,103.21.244.0/22,8.8.8.8/32",
                ["ForwardedHeaders:KnownNetworksV6"] = "2400:cb00::/32"
            })
            .Build();

        services.AddForwardedHeadersIfNeeded(config, FakeEnv("Production"));
        var sp = services.BuildServiceProvider();
        var opts = sp.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;

        opts.KnownNetworks.Should().HaveCount(4);
        opts.ForwardedHeaders.Should().HaveFlag(ForwardedHeaders.XForwardedFor);
        opts.ForwardedHeaders.Should().HaveFlag(ForwardedHeaders.XForwardedHost);
        opts.ForwardedHeaders.Should().HaveFlag(ForwardedHeaders.XForwardedProto);
    }

    [Fact]
    public void Production_EmptyConfig_ResultsInEmptyKnownNetworks()
    {
        var services = new ServiceCollection();
        var config = new ConfigurationBuilder().Build();

        services.AddForwardedHeadersIfNeeded(config, FakeEnv("Production"));
        var sp = services.BuildServiceProvider();
        var opts = sp.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;

        // No CIDR ranges configured → KnownNetworks remains empty.
        // The middleware will refuse to honour any X-Forwarded-* header, which is
        // the safe fail-closed default. Bicep is responsible for populating the
        // CF IP ranges in real Production.
        opts.KnownNetworks.Should().BeEmpty();
    }

    [Fact]
    public void Production_InvalidCidr_Skipped()
    {
        var services = new ServiceCollection();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ForwardedHeaders:KnownNetworksV4"] = "173.245.48.0/20,not-a-cidr,8.8.8.8/32"
            })
            .Build();

        services.AddForwardedHeadersIfNeeded(config, FakeEnv("Production"));
        var sp = services.BuildServiceProvider();
        var opts = sp.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;

        // Bad CIDR is silently skipped; the two valid ones make it in.
        opts.KnownNetworks.Should().HaveCount(2);
    }

    [Fact]
    public void Development_SkipsConfiguration()
    {
        // In dev we don't register any Configure<ForwardedHeadersOptions>, so the
        // default ASP.NET Core registration (which DOES include loopback in
        // KnownNetworks) is what wins. The contract: we don't add CF IPs.
        var services = new ServiceCollection();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ForwardedHeaders:KnownNetworksV4"] = "173.245.48.0/20"
            })
            .Build();

        services.AddForwardedHeadersIfNeeded(config, FakeEnv("Development"));

        // No ForwardedHeadersOptions configurer was registered for dev.
        var configures = services.Where(d => d.ServiceType.Name.Contains("ConfigureOptions") &&
                                              d.ServiceType.GenericTypeArguments.Length > 0 &&
                                              d.ServiceType.GenericTypeArguments[0] == typeof(ForwardedHeadersOptions));
        configures.Should().BeEmpty(
            "AddForwardedHeadersIfNeeded skips registration in Development");
    }

    private static HostingEnv FakeEnv(string envName) => new(envName);

    private sealed class HostingEnv : IHostEnvironment
    {
        public HostingEnv(string envName) => EnvironmentName = envName;
        public string EnvironmentName { get; set; }
        public string ApplicationName { get; set; } = "test";
        public string ContentRootPath { get; set; } = "/";
        public IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
