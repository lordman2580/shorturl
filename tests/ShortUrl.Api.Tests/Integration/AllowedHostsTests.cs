using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace ShortUrl.Api.Tests.Integration;

/// <summary>
/// Verifies the AllowedHosts middleware (P3-Sec-03) rejects requests carrying
/// a Host header that's not in the configured allow-list. ASP.NET Core wires
/// this automatically from the top-level "AllowedHosts" config key — we just
/// override it for the test scope.
/// </summary>
[Collection("Integration")]
public class AllowedHostsTests
{
    private readonly IntegrationFactory _factory;

    public AllowedHostsTests(IntegrationFactory factory)
    {
        _factory = factory;
    }

    private WebApplicationFactory<Program> RestrictedFactory(string allowedHosts) =>
        _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, cfg) =>
            {
                cfg.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AllowedHosts"] = allowedHosts
                });
            });
        });

    [Fact]
    public async Task ValidHost_PassesThrough()
    {
        // localhost is what TestServer uses by default, plus our allowed prod-style host.
        using var factory = RestrictedFactory("shorturl.test;localhost");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Host = "shorturl.test";

        var response = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UnknownHost_Returns400BadRequest()
    {
        using var factory = RestrictedFactory("shorturl.test;localhost");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Host = "evil.com";

        var response = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        // ASP.NET Core's HostFiltering middleware returns 400 (not 403) for unknown hosts.
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task WildcardHost_AcceptsAnything()
    {
        // Confirms dev-mode default ("*" in appsettings.json) doesn't filter.
        using var factory = RestrictedFactory("*");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Host = "anything.example";

        var response = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
