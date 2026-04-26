using System.Net;
using System.Net.Http.Json;
using ShortUrl.Api.Tests.Infrastructure;

namespace ShortUrl.Api.Tests;

public class StubEndpointsTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public StubEndpointsTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PostLinks_StubReturns501()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            new Uri("/api/links", UriKind.Relative),
            new { OriginalUrl = "https://example.com" });

        response.StatusCode.Should().Be(HttpStatusCode.NotImplemented);
    }

    [Fact]
    public async Task GetRedirect_StubReturns501()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync(new Uri("/abc123", UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.NotImplemented);
    }

    [Fact]
    public async Task GetStats_NoAuth_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync(new Uri("/api/links/abc/stats", UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
