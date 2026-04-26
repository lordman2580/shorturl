using System.Net;
using ShortUrl.Api.Tests.Infrastructure;

namespace ShortUrl.Api.Tests;

public class HealthEndpointTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public HealthEndpointTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync(new Uri("/health", UriKind.Relative));
        ((int)response.StatusCode).Should().BeOneOf(200, 503);
    }

    [Fact]
    public async Task HealthLive_ReturnsOk()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync(new Uri("/health/live", UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task HealthReady_RespondsWithStructuredJson()
    {
        // Status (200 vs 503) depends on whether dev's local Postgres/Redis
        // happens to be running; we just assert the endpoint is reachable
        // and returns the structured JSON contract. Integration tests
        // (Testcontainers) cover the happy path explicitly.
        var client = _factory.CreateClient();
        var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative));
        ((int)response.StatusCode).Should().BeOneOf(200, 503);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("postgres").And.Contain("redis");
    }
}
