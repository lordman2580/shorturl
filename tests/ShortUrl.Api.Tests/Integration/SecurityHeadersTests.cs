using System.Net;

namespace ShortUrl.Api.Tests.Integration;

/// <summary>
/// Verifies security headers (P3-Sec-07) attached by the NetEscapades middleware:
/// X-Content-Type-Options, X-Frame-Options, Referrer-Policy, and HSTS.
/// Server header should be removed.
/// </summary>
[Collection("Integration")]
public class SecurityHeadersTests
{
    private readonly IntegrationFactory _factory;

    public SecurityHeadersTests(IntegrationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Response_Includes_XContentTypeOptions_Nosniff()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.GetValues("X-Content-Type-Options").Should().Contain("nosniff");
    }

    [Fact]
    public async Task Response_Includes_XFrameOptions_Deny()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        response.Headers.GetValues("X-Frame-Options").Should().Contain("DENY");
    }

    [Fact]
    public async Task Response_Includes_ReferrerPolicy()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        // Default policy from AddDefaultSecurityHeaders is "strict-origin-when-cross-origin".
        response.Headers.Should().Contain(h => h.Key == "Referrer-Policy");
    }

    [Fact]
    public async Task Response_DoesNotInclude_ServerHeader()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        // Kestrel's default Server: Kestrel header is removed by RemoveServerHeader.
        // (Note: TestServer doesn't add Kestrel's header anyway, so this is mostly a
        // smoke check that the directive doesn't break the pipeline.)
        response.Headers.Server.Should().BeEmpty();
    }
}
