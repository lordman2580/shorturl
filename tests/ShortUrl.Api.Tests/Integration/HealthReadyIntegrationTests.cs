using System.Net;

namespace ShortUrl.Api.Tests.Integration;

[Collection("Integration")]
public class HealthReadyIntegrationTests
{
    private readonly IntegrationFactory _factory;

    public HealthReadyIntegrationTests(IntegrationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task HealthReady_WithRealDeps_Returns200()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("postgres").And.Contain("redis");
    }

    [Fact]
    public async Task HealthLive_AlwaysReturns200()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync(new Uri("/health/live", UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
