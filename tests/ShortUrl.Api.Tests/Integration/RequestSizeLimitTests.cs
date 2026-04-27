using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ShortUrl.Api.Tests.Integration;

/// <summary>
/// Verifies the Kestrel request body cap (P3-Sec-05). Default 4 KB; rejecting
/// 30 MB defaults that come with Kestrel out of the box.
/// </summary>
[Collection("Integration")]
public class RequestSizeLimitTests
{
    private readonly IntegrationFactory _factory;

    public RequestSizeLimitTests(IntegrationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task BodyOverLimit_Returns413()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // Build a body larger than the 4 KB default cap. 8 KB is comfortably over.
        var oversized = new string('x', 8 * 1024);
        var content = new StringContent(
            $"{{\"originalUrl\":\"https://example.com/{oversized}\"}}",
            Encoding.UTF8);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        var response = await client.PostAsync(new Uri("/api/links", UriKind.Relative), content);

        // Kestrel rejects mid-stream with 413 PayloadTooLarge.
        response.StatusCode.Should().Be(HttpStatusCode.RequestEntityTooLarge);
    }

    [Fact]
    public async Task BodyUnderLimit_PassesKestrelGate()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // ~200 bytes — well under the 4 KB cap.
        var content = new StringContent(
            "{\"originalUrl\":\"https://example.com/under-limit\"}",
            Encoding.UTF8);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        var response = await client.PostAsync(new Uri("/api/links", UriKind.Relative), content);

        // We don't care about the business outcome (could be 201 or 429 depending on
        // ordering); we just confirm Kestrel did NOT short-circuit with 413.
        response.StatusCode.Should().NotBe(HttpStatusCode.RequestEntityTooLarge);
    }
}
