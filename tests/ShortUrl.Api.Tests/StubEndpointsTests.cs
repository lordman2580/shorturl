using System.Net;
using System.Net.Http.Json;
using ShortUrl.Api.Tests.Infrastructure;

namespace ShortUrl.Api.Tests;

/// <summary>
/// Smoke tests against the boot pipeline. After P1 the create/redirect paths
/// are real implementations; we wire substitutes for I/O so the host runs
/// without docker. The asserts below cover wiring + status mapping, not
/// real persistence (Testcontainers integration tests handle that).
/// </summary>
public class StubEndpointsTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public StubEndpointsTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PostLinks_ValidPayload_Returns201()
    {
        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var response = await client.PostAsJsonAsync(
            new Uri("/api/links", UriKind.Relative),
            new { OriginalUrl = "https://example.com" });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();
    }

    [Fact]
    public async Task PostLinks_InvalidUrl_Returns400()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            new Uri("/api/links", UriKind.Relative),
            new { OriginalUrl = "not-a-url" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetRedirect_UnknownCode_Returns404()
    {
        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var response = await client.GetAsync(new Uri("/abc123", UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetStats_NoAuth_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync(new Uri("/api/links/abc/stats", UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DeleteLink_NoAuth_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.DeleteAsync(new Uri("/api/links/abc", UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
