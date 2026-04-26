using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using ShortUrl.Domain.Enums;
using StackExchange.Redis;

namespace ShortUrl.Api.Tests.Integration;

[Collection("Integration")]
public class RateLimitIntegrationTests : IAsyncLifetime
{
    private readonly IntegrationFactory _factory;

    public RateLimitIntegrationTests(IntegrationFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        // Wipe Redis so prior tests don't bleed state into this run.
        using var mux = await ConnectionMultiplexer.ConnectAsync(
            _factory.RedisConnectionString + ",allowAdmin=true");
        var server = mux.GetServer(mux.GetEndPoints().First());
        await server.FlushAllDatabasesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task FreeUser_SecondCreate_Returns429()
    {
        var client = _factory.CreateClientWithRole(UserRole.FreeUser, Guid.NewGuid());

        var first = await Post(client, "https://example.com/free-1");
        var second = await Post(client, "https://example.com/free-2");

        first.StatusCode.Should().Be(HttpStatusCode.Created);
        second.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        second.Headers.RetryAfter.Should().NotBeNull();
    }

    [Fact]
    public async Task PaidUser_SecondCreateWithin5min_Returns429()
    {
        var client = _factory.CreateClientWithRole(UserRole.PaidUser, Guid.NewGuid());

        var first = await Post(client, "https://example.com/paid-1");
        var second = await Post(client, "https://example.com/paid-2");

        first.StatusCode.Should().Be(HttpStatusCode.Created);
        second.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task Admin_TenConsecutive_AllSucceed()
    {
        var client = _factory.CreateClientWithRole(UserRole.Admin, Guid.NewGuid());

        for (var i = 0; i < 10; i++)
        {
            var res = await Post(client, $"https://example.com/admin-{i}");
            res.StatusCode.Should().Be(HttpStatusCode.Created, $"iteration {i} should not be limited");
        }
    }

    [Fact]
    public async Task Anonymous_SecondCreateSameIp_Returns429()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var first = await Post(client, "https://example.com/anon-1");
        var second = await Post(client, "https://example.com/anon-2");

        first.StatusCode.Should().Be(HttpStatusCode.Created);
        second.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    private static Task<HttpResponseMessage> Post(HttpClient client, string url)
        => client.PostAsJsonAsync(
            new Uri("/api/links", UriKind.Relative),
            new { OriginalUrl = url });
}
