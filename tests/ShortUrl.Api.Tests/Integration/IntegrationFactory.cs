using System.Security.Claims;
using System.Text.Encodings.Web;
using Dapper;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Npgsql;
using ShortUrl.Domain.Constants;
using ShortUrl.Domain.Enums;
using ShortUrl.Infrastructure.Options;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;

namespace ShortUrl.Api.Tests.Integration;

/// <summary>
/// Spins up real PostgreSQL + Redis containers, lets DbUp create the schema,
/// and exposes a JWT issuer so tests can drive role-based scenarios.
/// </summary>
public sealed class IntegrationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("shorturl_test")
        .WithUsername("test")
        .WithPassword("test")
        .Build();

    private readonly RedisContainer _redis = new RedisBuilder()
        .WithImage("redis:7-alpine")
        .Build();

    public string PostgresConnectionString => _postgres.GetConnectionString();
    public string RedisConnectionString => _redis.GetConnectionString();

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _redis.StartAsync());
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await Task.WhenAll(_postgres.DisposeAsync().AsTask(), _redis.DisposeAsync().AsTask());
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, cfg) =>
        {
            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:ConnectionString"] = PostgresConnectionString,
                ["Database:RunMigrationsOnStartup"] = "true",
                ["Redis:ConnectionString"] = RedisConnectionString,
                ["Cache:UseRedis"] = "true",
                ["Cache:MemoryTtl"] = "00:00:30",
                ["Cache:RedisTtl"] = "00:05:00",
                ["Auth:SigningKey"] = Convert.ToBase64String(new byte[32]),
                ["Auth:GoogleClientId"] = "test",
                ["Auth:GoogleClientSecret"] = "test",
                ["Secrets:RequireEncryption"] = "false",
                ["Observability:Enabled"] = "false",
                ["RateLimit:GlobalIp:Enabled"] = "false"
            });
        });

        builder.ConfigureServices(services =>
        {
            // Headers-based auth for tests: read X-Test-User-Id / X-Test-Role
            // and synthesize a ClaimsPrincipal so we don't need to sign real JWTs.
            services.PostConfigure<AuthenticationOptions>(o =>
            {
                o.DefaultScheme = TestAuthHandler.SchemeName;
                o.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                o.DefaultChallengeScheme = TestAuthHandler.SchemeName;
            });
            services.AddAuthentication(TestAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
        });

        return base.CreateHost(builder);
    }

    public HttpClient CreateClientWithRole(UserRole? role, Guid? userId = null, string? clientIp = null)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        if (role.HasValue)
        {
            var id = userId ?? Guid.NewGuid();
            // Seed the user so short_links.owner_id FK is satisfied. In production the
            // OAuth callback inserts users; tests bypass that round-trip.
            SeedUserAsync(id, role.Value).GetAwaiter().GetResult();
            client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, RoleConstants.NameOf(role.Value));
            client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, id.ToString());
        }
        if (clientIp is not null)
        {
            client.DefaultRequestHeaders.Add("X-Forwarded-For", clientIp);
        }
        return client;
    }

    public async Task SeedUserAsync(Guid id, UserRole role)
    {
        await using var conn = new NpgsqlConnection(PostgresConnectionString);
        await conn.OpenAsync();
        const string sql = """
            INSERT INTO users (id, provider, subject, email, role_id)
            VALUES (@id, 'google', @subject, NULL, @roleId)
            ON CONFLICT (provider, subject) DO NOTHING
            """;
        await conn.ExecuteAsync(sql, new
        {
            id,
            subject = id.ToString(),
            roleId = RoleConstants.IdOf(role)
        });
    }
}

internal sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "TestAuth";
    public const string RoleHeader = "X-Test-Role";
    public const string UserHeader = "X-Test-User-Id";

    public TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        Microsoft.Extensions.Logging.ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder) { }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(RoleHeader, out var role))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }
        var userId = Request.Headers[UserHeader].ToString();
        if (!Guid.TryParse(userId, out _))
        {
            return Task.FromResult(AuthenticateResult.Fail("missing X-Test-User-Id"));
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId),
            new("sub", userId),
            new(ClaimTypes.Role, role.ToString())
        };
        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }
}
