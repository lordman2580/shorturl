using ShortUrl.Infrastructure.Persistence.Migrations;

namespace ShortUrl.Api.Startup;

public static class HostStartupExtensions
{
    /// <summary>
    /// Runs DbUp migrations before the app accepts traffic.
    /// SecretsStartupValidator runs as IHostedService and is triggered on Run().
    /// </summary>
    public static async Task RunMigrationsAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(services);

        await using var scope = services.CreateAsyncScope();
        var runner = scope.ServiceProvider.GetRequiredService<DbUpRunner>();
        await runner.RunAsync(ct);
    }
}
