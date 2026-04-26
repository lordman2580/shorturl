using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using ShortUrl.Application.Abstractions.Caching;
using ShortUrl.Application.Abstractions.Messaging;
using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Application.Abstractions.RateLimiting;
using ShortUrl.Application.Abstractions.ShortCodeGenerator;
using ShortUrl.Domain.ValueObjects;
using ShortUrl.Infrastructure.BackgroundJobs;
using StackExchange.Redis;

namespace ShortUrl.Api.Tests.Infrastructure;

/// <summary>
/// Smoke-test factory: skips DbUp (config flag) and replaces network-dependent
/// services with substitutes so the host boots without docker.
/// </summary>
public sealed class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, cfg) =>
        {
            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:ConnectionString"] = "Host=localhost;Database=test;Username=x;Password=y",
                ["Database:RunMigrationsOnStartup"] = "false",
                ["Redis:ConnectionString"] = "localhost:6379",
                ["Cache:UseRedis"] = "false",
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
            ReplaceWithSubstitute<IConnectionMultiplexer>(services);
            ReplaceWithSubstitute<IShortLinkCache>(services);
            ReplaceWithSubstitute<IClickEventQueue>(services);

            // Rate limiter: always allow so the test reaches the stub service (which throws NIE → 501).
            var rlDescriptors = services.Where(d => d.ServiceType == typeof(ICreateShortLinkRateLimiter)).ToList();
            foreach (var d in rlDescriptors) services.Remove(d);
            services.AddSingleton<ICreateShortLinkRateLimiter>(_ =>
            {
                var sub = Substitute.For<ICreateShortLinkRateLimiter>();
                sub.CheckAndConsumeAsync(default, default, default, default)
                    .ReturnsForAnyArgs(Task.FromResult(new RateLimitResult(true, null)));
                return sub;
            });
            ReplaceWithSubstitute<IShortLinkRepository>(services);
            ReplaceWithSubstitute<IClickEventRepository>(services);
            ReplaceWithSubstitute<IUserRepository>(services);
            ReplaceWithSubstitute<IRoleRepository>(services);
            ReplaceWithSubstitute<IUnitOfWork>(services);
            ReplaceWithSubstitute<IDbConnectionFactory>(services);

            // Generator: return a stable predictable code so create-flow smoke
            // tests can assert on the response payload without standing up DB.
            var genDescriptors = services.Where(d => d.ServiceType == typeof(IShortCodeGenerator)).ToList();
            foreach (var d in genDescriptors) services.Remove(d);
            services.AddSingleton<IShortCodeGenerator>(_ =>
            {
                var sub = Substitute.For<IShortCodeGenerator>();
                sub.GenerateAsync(default!, default)
                    .ReturnsForAnyArgs(Task.FromResult(ShortCode.FromBase62(1_000_000)));
                return sub;
            });

            // Drop the click flush BackgroundService so its NIE doesn't take the host down.
            var hosted = services
                .Where(d => d.ServiceType == typeof(IHostedService)
                         && d.ImplementationType == typeof(ClickEventFlushService))
                .ToList();
            foreach (var d in hosted) services.Remove(d);
        });

        return base.CreateHost(builder);
    }

    private static void ReplaceWithSubstitute<T>(IServiceCollection services) where T : class
    {
        var descriptors = services.Where(d => d.ServiceType == typeof(T)).ToList();
        foreach (var d in descriptors) services.Remove(d);
        services.AddSingleton(_ => Substitute.For<T>());
    }
}
