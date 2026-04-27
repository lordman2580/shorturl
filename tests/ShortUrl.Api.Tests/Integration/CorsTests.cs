using System.Net;
using System.Net.Http;

namespace ShortUrl.Api.Tests.Integration;

/// <summary>
/// Verifies the global CORS policy (P3-Sec-04). The Public policy attaches
/// <c>Access-Control-Allow-Origin: *</c> for cross-origin browser callers and
/// rejects credentialed requests on the same path.
/// </summary>
[Collection("Integration")]
public class CorsTests
{
    private readonly IntegrationFactory _factory;

    public CorsTests(IntegrationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PreflightOptionsRequest_ReturnsAccessControlAllowOrigin()
    {
        var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, new Uri("/health/live", UriKind.Relative));
        request.Headers.Add("Origin", "https://demo.example.com");
        request.Headers.Add("Access-Control-Request-Method", "GET");

        var response = await client.SendAsync(request);

        // Public policy → AllowAnyOrigin → "*"
        response.Headers.GetValues("Access-Control-Allow-Origin").Should().Contain("*");
    }

    [Fact]
    public async Task SimpleGetWithOriginHeader_GetsAllowOriginInResponse()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", "https://demo.example.com");

        var response = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.GetValues("Access-Control-Allow-Origin").Should().Contain("*");
    }
}
