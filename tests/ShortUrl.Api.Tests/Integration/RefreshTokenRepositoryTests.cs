using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Domain.Constants;
using ShortUrl.Domain.Enums;

namespace ShortUrl.Api.Tests.Integration;

/// <summary>
/// End-to-end tests for the Postgres-backed refresh token repository (P3-Sec-09).
/// Uses the real Testcontainers Postgres so SHA-256 hashing, UNIQUE constraint,
/// and the rotate-or-revoke-all replay defence are exercised against a live DB.
/// </summary>
[Collection("Integration")]
public class RefreshTokenRepositoryTests : IAsyncLifetime
{
    private readonly IntegrationFactory _factory;
    private Guid _userId;

    public RefreshTokenRepositoryTests(IntegrationFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        _userId = Guid.NewGuid();
        await _factory.SeedUserAsync(_userId, UserRole.FreeUser);
        // Wipe refresh tokens from prior tests for this user.
        await using var conn = new NpgsqlConnection(_factory.PostgresConnectionString);
        await conn.OpenAsync();
        await conn.ExecuteAsync("DELETE FROM refresh_tokens WHERE user_id = @userId", new { userId = _userId });
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private IRefreshTokenRepository Repo()
    {
        // Resolve a fresh scope so we get a clean IUnitOfWork (Scoped).
        var scope = _factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<IRefreshTokenRepository>();
    }

    [Fact]
    public async Task IssueAsync_ReturnsPlainToken_AndPersistsHashedRow()
    {
        var issued = await Repo().IssueAsync(_userId, default);

        issued.PlainToken.Should().NotBeNullOrWhiteSpace();
        issued.ExpiresAt.Should().BeAfter(DateTimeOffset.UtcNow.AddMinutes(1));

        await using var conn = new NpgsqlConnection(_factory.PostgresConnectionString);
        var count = await conn.ExecuteScalarAsync<long>(
            "SELECT COUNT(*) FROM refresh_tokens WHERE user_id = @userId AND revoked_at IS NULL",
            new { userId = _userId });
        count.Should().Be(1);

        // The DB row should NOT contain the plaintext.
        var hash = await conn.ExecuteScalarAsync<string>(
            "SELECT token_hash FROM refresh_tokens WHERE user_id = @userId LIMIT 1",
            new { userId = _userId });
        hash.Should().NotBeNull();
        hash.Should().NotBe(issued.PlainToken);
        hash!.Length.Should().Be(64, "SHA-256 hex is 64 chars");
    }

    [Fact]
    public async Task ValidateAndRotate_ValidToken_RotatesAndReturnsNewToken()
    {
        var issued = await Repo().IssueAsync(_userId, default);

        var rotated = await Repo().ValidateAndRotateAsync(issued.PlainToken, default);

        rotated.Should().NotBeNull();
        rotated!.User.Id.Should().Be(_userId);
        rotated.NewToken.PlainToken.Should().NotBe(issued.PlainToken);

        // Old one is now revoked, new one is the only active one.
        await using var conn = new NpgsqlConnection(_factory.PostgresConnectionString);
        var active = await conn.ExecuteScalarAsync<long>(
            "SELECT COUNT(*) FROM refresh_tokens WHERE user_id = @userId AND revoked_at IS NULL",
            new { userId = _userId });
        active.Should().Be(1);
    }

    [Fact]
    public async Task ValidateAndRotate_UnknownToken_ReturnsNull()
    {
        var result = await Repo().ValidateAndRotateAsync("definitely-not-a-real-token", default);
        result.Should().BeNull();
    }

    [Fact]
    public async Task ValidateAndRotate_ReplayOfRevokedToken_RevokesAllForUser()
    {
        // Issue two tokens (e.g. user signed in on phone + laptop).
        var t1 = await Repo().IssueAsync(_userId, default);
        var t2 = await Repo().IssueAsync(_userId, default);

        // First rotation succeeds.
        var rotated = await Repo().ValidateAndRotateAsync(t1.PlainToken, default);
        rotated.Should().NotBeNull();

        // Replay of t1 (which is now revoked) → null AND nukes t2 + the rotation result.
        var replay = await Repo().ValidateAndRotateAsync(t1.PlainToken, default);
        replay.Should().BeNull();

        await using var conn = new NpgsqlConnection(_factory.PostgresConnectionString);
        var active = await conn.ExecuteScalarAsync<long>(
            "SELECT COUNT(*) FROM refresh_tokens WHERE user_id = @userId AND revoked_at IS NULL",
            new { userId = _userId });
        active.Should().Be(0, "replay defence revokes ALL of the user's tokens");
    }

    [Fact]
    public async Task RevokeAsync_KnownToken_MarksRevoked_ReturnsTrue()
    {
        var issued = await Repo().IssueAsync(_userId, default);

        var revoked = await Repo().RevokeAsync(issued.PlainToken, default);
        revoked.Should().BeTrue();

        var rotateAfter = await Repo().ValidateAndRotateAsync(issued.PlainToken, default);
        rotateAfter.Should().BeNull();
    }

    [Fact]
    public async Task RevokeAllForUserAsync_RevokesEveryActiveToken()
    {
        await Repo().IssueAsync(_userId, default);
        await Repo().IssueAsync(_userId, default);
        await Repo().IssueAsync(_userId, default);

        var n = await Repo().RevokeAllForUserAsync(_userId, default);
        n.Should().Be(3);

        await using var conn = new NpgsqlConnection(_factory.PostgresConnectionString);
        var active = await conn.ExecuteScalarAsync<long>(
            "SELECT COUNT(*) FROM refresh_tokens WHERE user_id = @userId AND revoked_at IS NULL",
            new { userId = _userId });
        active.Should().Be(0);
    }
}
