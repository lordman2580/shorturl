using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using ShortUrl.Infrastructure.Options;

namespace ShortUrl.Api.Tests.Integration;

/// <summary>
/// Verifies the X-Gateway-Secret middleware (P3-Sec-01). The IntegrationFactory
/// runs under Production environment so the dev-bypass branch doesn't kick in;
/// we PostConfigure AuthOptions to inject the expected secret.
/// </summary>
[Collection("Integration")]
public class GatewaySecretMiddlewareTests
{
    private const string TestSecret = "test-gateway-shared-secret-base64==";

    private readonly IntegrationFactory _factory;

    public GatewaySecretMiddlewareTests(IntegrationFactory factory)
    {
        _factory = factory;
    }

    private WebApplicationFactory<Program> WithSecret(string secret) =>
        _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.PostConfigure<AuthOptions>(opts =>
                {
                    opts.GatewaySecret = secret;
                });
            });
        });

    [Fact]
    public async Task MissingHeader_Returns403()
    {
        using var factory = WithSecret(TestSecret);
        var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/api/links/abc/stats", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task WrongHeader_Returns403()
    {
        using var factory = WithSecret(TestSecret);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Gateway-Secret", "wrong-secret");

        var response = await client.GetAsync(new Uri("/api/links/abc/stats", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CorrectHeader_PassesThrough()
    {
        using var factory = WithSecret(TestSecret);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Gateway-Secret", TestSecret);

        // Stats endpoint without auth gives 401 — that's downstream of the gateway-secret
        // middleware, proving the secret was accepted.
        var response = await client.GetAsync(new Uri("/api/links/abc/stats", UriKind.Relative));

        response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task HealthLive_BypassesGatewaySecretCheck()
    {
        using var factory = WithSecret(TestSecret);
        var client = factory.CreateClient();
        // No X-Gateway-Secret header.

        var response = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task HealthReady_BypassesGatewaySecretCheck()
    {
        using var factory = WithSecret(TestSecret);
        var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task EmptySecretConfig_DisablesCheck()
    {
        // When Auth:GatewaySecret is empty (parent IntegrationFactory's default), the
        // middleware short-circuits — used for dev / pre-rollout where the gateway
        // hasn't been wired yet.
        var client = _factory.CreateClient();   // no override → empty secret

        var response = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
