using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using ShortUrl.Application.Abstractions.Caching;
using ShortUrl.Application.Abstractions.Messaging;
using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Application.Abstractions.RateLimiting;
using ShortUrl.Application.Abstractions.Security;
using ShortUrl.Application.Abstractions.ShortCodeGenerator;
using ShortUrl.Application.Abstractions.Time;
using ShortUrl.Infrastructure.BackgroundJobs;
using ShortUrl.Infrastructure.Caching;
using ShortUrl.Infrastructure.Options;
using ShortUrl.Infrastructure.Persistence;
using ShortUrl.Infrastructure.Persistence.Migrations;
using ShortUrl.Infrastructure.Persistence.Repositories;
using ShortUrl.Infrastructure.RateLimiting;
using ShortUrl.Infrastructure.Security;
using ShortUrl.Infrastructure.ShortCodeGeneration;
using ShortUrl.Infrastructure.Time;
using StackExchange.Redis;

namespace ShortUrl.Infrastructure.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        // Options — bind + validate on start
        services.AddOptions<DatabaseOptions>()
            .Bind(config.GetSection(DatabaseOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<RedisOptions>()
            .Bind(config.GetSection(RedisOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<CacheOptions>()
            .Bind(config.GetSection(CacheOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<ClickFlushOptions>()
            .Bind(config.GetSection(ClickFlushOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<RateLimitOptions>()
            .Bind(config.GetSection(RateLimitOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<SecretsOptions>()
            .Bind(config.GetSection(SecretsOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<AuthOptions>()
            .Bind(config.GetSection(AuthOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Time
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

        // Security
        services.AddSingleton<ISecretProtector, AesSecretProtector>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddHostedService<SecretsStartupValidator>();

        // Persistence
        services.AddSingleton<IDbConnectionFactory, NpgsqlDbConnectionFactory>();
        services.AddScoped<IUnitOfWork, DapperUnitOfWork>();
        services.AddScoped<IShortLinkRepository, ShortLinkRepository>();
        services.AddScoped<IClickEventRepository, ClickEventRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddSingleton<DbUpRunner>();

        // Cache — single hybrid implementation
        services.AddMemoryCache();
        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var opts = sp.GetRequiredService<IOptions<RedisOptions>>().Value;
            return ConnectionMultiplexer.Connect(opts.ConnectionString);
        });
        services.AddSingleton<IShortLinkCache, HybridShortLinkCache>();

        // Background jobs
        services.AddSingleton<IClickEventQueue, ChannelClickEventQueue>();
        services.AddHostedService<ClickEventFlushService>();

        // Short code generation
        services.AddSingleton<IShortCodeGenerator, Base62ShortCodeGenerator>();

        // Rate limiting (single implementation)
        services.AddSingleton<ICreateShortLinkRateLimiter, RedisCreateShortLinkRateLimiter>();

        return services;
    }
}
