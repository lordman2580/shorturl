using System.Net;
using System.Net.Http.Json;

namespace ShortUrl.Api.Tests.Integration;

/// <summary>
/// Verifies <c>POST /auth/dev/sign-in</c> (the dev-only test sign-in helper).
/// Each successful call must mint a fresh refresh token even for the same demo
/// user — the frontend "demo user" tab depends on this for end-to-end testing
/// without round-tripping real Google OAuth.
/// </summary>
[Collection("Integration")]
public class DevSignInTests
{
    private readonly IntegrationFactory _factory;

    public DevSignInTests(IntegrationFactory factory)
    {
        _factory = factory;
    }

    private sealed record SignInBody(string UserId, string? DisplayName, string? Email, string? Role);

    private sealed record SignInResult(
        string AccessToken,
        DateTimeOffset ExpiresAt,
        string Role,
        string RefreshToken,
        DateTimeOffset RefreshTokenExpiresAt,
        Guid UserSubject,
        string UserEmail);

    [Fact]
    public async Task ValidUser_ReturnsAccessAndRefresh()
    {
        var client = _factory.CreateClient();

        var resp = await client.PostAsJsonAsync(
            new Uri("/auth/dev/sign-in", UriKind.Relative),
            new SignInBody("jl", "Jamie Lin", "jamie@sh.rt", "free_user"));

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<SignInResult>();
        body.Should().NotBeNull();
        body!.AccessToken.Should().NotBeNullOrWhiteSpace();
        body.RefreshToken.Should().NotBeNullOrWhiteSpace();
        body.Role.Should().Be("free_user");
        body.UserSubject.Should().NotBe(Guid.Empty);
    }

    [Fact]
    public async Task SameUser_TwoCalls_GetDifferentRefreshTokens()
    {
        var client = _factory.CreateClient();
        var body = new SignInBody("rk", "Riku Kato", "riku@sh.rt", null);

        var first = await (await client.PostAsJsonAsync(
            new Uri("/auth/dev/sign-in", UriKind.Relative), body))
            .Content.ReadFromJsonAsync<SignInResult>();
        var second = await (await client.PostAsJsonAsync(
            new Uri("/auth/dev/sign-in", UriKind.Relative), body))
            .Content.ReadFromJsonAsync<SignInResult>();

        first.Should().NotBeNull();
        second.Should().NotBeNull();
        first!.UserSubject.Should().Be(second!.UserSubject, "same userId → upsert returns same user row");
        first.RefreshToken.Should().NotBe(second.RefreshToken, "each call issues a fresh refresh token");
    }

    [Fact]
    public async Task MissingUserId_Returns400()
    {
        var client = _factory.CreateClient();

        var resp = await client.PostAsJsonAsync(
            new Uri("/auth/dev/sign-in", UriKind.Relative),
            new SignInBody("", "x", "x@x", null));

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UnknownRole_DefaultsToFreeUser()
    {
        var client = _factory.CreateClient();

        var resp = await client.PostAsJsonAsync(
            new Uri("/auth/dev/sign-in", UriKind.Relative),
            new SignInBody("vn", "Vera Nuñez", "vera@sh.rt", "garbage"));

        var body = await resp.Content.ReadFromJsonAsync<SignInResult>();
        body!.Role.Should().Be("free_user");
    }

    [Fact]
    public async Task IssuedRefreshToken_Validates_AndUserCanRefresh()
    {
        var client = _factory.CreateClient();
        var signIn = await (await client.PostAsJsonAsync(
            new Uri("/auth/dev/sign-in", UriKind.Relative),
            new SignInBody("jl-rotate", "Jamie", "jamie-rotate@sh.rt", "free_user")))
            .Content.ReadFromJsonAsync<SignInResult>();

        // Use the refresh token via the production /auth/refresh path.
        var refresh = await client.PostAsJsonAsync(
            new Uri("/auth/refresh", UriKind.Relative),
            new { refreshToken = signIn!.RefreshToken });

        refresh.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task LogoutRevokesRefreshToken()
    {
        var client = _factory.CreateClient();
        var signIn = await (await client.PostAsJsonAsync(
            new Uri("/auth/dev/sign-in", UriKind.Relative),
            new SignInBody("jl-logout", "Jamie", "jamie-logout@sh.rt", "free_user")))
            .Content.ReadFromJsonAsync<SignInResult>();

        var logout = await client.PostAsJsonAsync(
            new Uri("/auth/logout", UriKind.Relative),
            new { refreshToken = signIn!.RefreshToken });
        logout.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Subsequent /auth/refresh with the now-revoked token must fail.
        var refresh = await client.PostAsJsonAsync(
            new Uri("/auth/refresh", UriKind.Relative),
            new { refreshToken = signIn.RefreshToken });
        refresh.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
