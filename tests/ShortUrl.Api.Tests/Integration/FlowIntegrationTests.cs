using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using ShortUrl.Domain.Enums;
using StackExchange.Redis;

namespace ShortUrl.Api.Tests.Integration;

[Collection("Integration")]
public class FlowIntegrationTests : IAsyncLifetime
{
    private readonly IntegrationFactory _factory;

    public FlowIntegrationTests(IntegrationFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        using var mux = await ConnectionMultiplexer.ConnectAsync(
            _factory.RedisConnectionString + ",allowAdmin=true");
        var server = mux.GetServer(mux.GetEndPoints().First());
        await server.FlushAllDatabasesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static string CodeFromLocation(HttpResponseMessage response)
    {
        // Location is now an absolute URL (http://localhost:NNN/code) — strip the path.
        var loc = response.Headers.Location;
        loc.Should().NotBeNull();
        var path = loc!.IsAbsoluteUri ? loc.AbsolutePath : loc.OriginalString;
        return path.TrimStart('/');
    }

    [Fact]
    public async Task CreateThenRedirect_Roundtrip()
    {
        var owner = Guid.NewGuid();
        var auth = _factory.CreateClientWithRole(UserRole.PaidUser, owner);
        var anon = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var create = await auth.PostAsJsonAsync(
            new Uri("/api/links", UriKind.Relative),
            new { OriginalUrl = "https://example.com/round" });
        create.StatusCode.Should().Be(HttpStatusCode.Created);
        var code = CodeFromLocation(create);

        var redirect = await anon.GetAsync(new Uri($"/{code}", UriKind.Relative));
        redirect.StatusCode.Should().Be(HttpStatusCode.Redirect);
        redirect.Headers.Location!.OriginalString.Should().Be("https://example.com/round");
    }

    [Fact]
    public async Task Stats_Owner_ReturnsTotals()
    {
        var owner = Guid.NewGuid();
        var auth = _factory.CreateClientWithRole(UserRole.PaidUser, owner);

        var create = await auth.PostAsJsonAsync(
            new Uri("/api/links", UriKind.Relative),
            new { OriginalUrl = "https://example.com/stats" });
        create.StatusCode.Should().Be(HttpStatusCode.Created);
        var code = CodeFromLocation(create);

        var stats = await auth.GetAsync(new Uri($"/api/links/{code}/stats", UriKind.Relative));
        stats.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Stats_NonOwner_Returns403()
    {
        var owner = Guid.NewGuid();
        var ownerClient = _factory.CreateClientWithRole(UserRole.PaidUser, owner);
        var stranger = _factory.CreateClientWithRole(UserRole.PaidUser, Guid.NewGuid());

        var create = await ownerClient.PostAsJsonAsync(
            new Uri("/api/links", UriKind.Relative),
            new { OriginalUrl = "https://example.com/private" });
        var code = CodeFromLocation(create);

        var probe = await stranger.GetAsync(new Uri($"/api/links/{code}/stats", UriKind.Relative));
        probe.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Delete_Owner_Removes_LinkAndCache()
    {
        var owner = Guid.NewGuid();
        var auth = _factory.CreateClientWithRole(UserRole.PaidUser, owner);
        var anon = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var create = await auth.PostAsJsonAsync(
            new Uri("/api/links", UriKind.Relative),
            new { OriginalUrl = "https://example.com/del" });
        var code = CodeFromLocation(create);

        var del = await auth.DeleteAsync(new Uri($"/api/links/{code}", UriKind.Relative));
        del.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var follow = await anon.GetAsync(new Uri($"/{code}", UriKind.Relative));
        follow.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CustomAlias_Conflict_Returns409()
    {
        var auth = _factory.CreateClientWithRole(UserRole.Admin, Guid.NewGuid());

        var first = await auth.PostAsJsonAsync(
            new Uri("/api/links", UriKind.Relative),
            new { OriginalUrl = "https://example.com/alias", CustomAlias = "MyAliasABC" });
        first.StatusCode.Should().Be(HttpStatusCode.Created);

        var dup = await auth.PostAsJsonAsync(
            new Uri("/api/links", UriKind.Relative),
            new { OriginalUrl = "https://example.com/other", CustomAlias = "MyAliasABC" });
        dup.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}
