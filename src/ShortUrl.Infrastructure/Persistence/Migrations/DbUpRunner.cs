using DbUp;
using DbUp.Engine;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShortUrl.Infrastructure.Options;

namespace ShortUrl.Infrastructure.Persistence.Migrations;

public sealed class DbUpRunner
{
    private readonly DatabaseOptions _opts;
    private readonly ILogger<DbUpRunner> _logger;

    public DbUpRunner(IOptions<DatabaseOptions> opts, ILogger<DbUpRunner> logger)
    {
        _opts = opts.Value;
        _logger = logger;
    }

    /// <summary>
    /// Runs all embedded SQL scripts under
    /// <c>ShortUrl.Infrastructure.Persistence.Migrations.Scripts.*.sql</c>
    /// in alphabetical order. DbUp records executed scripts in the
    /// <c>schemaversions</c> table so reruns are idempotent.
    /// </summary>
    public Task<DatabaseUpgradeResult> RunAsync(CancellationToken ct = default)
    {
        if (!_opts.RunMigrationsOnStartup)
        {
            _logger.LogInformation("Skipping DbUp migrations (Database:RunMigrationsOnStartup = false).");
            return Task.FromResult(new DatabaseUpgradeResult(
                Array.Empty<SqlScript>(), true, null, null));
        }

        var assembly = typeof(DbUpRunner).Assembly;
        EnsureDatabase.For.PostgresqlDatabase(_opts.ConnectionString);

        var upgrader = DeployChanges.To
            .PostgresqlDatabase(_opts.ConnectionString)
            .WithScriptsEmbeddedInAssembly(assembly,
                static name => name.Contains(".Migrations.Scripts.", StringComparison.Ordinal)
                            && name.EndsWith(".sql", StringComparison.Ordinal))
            .LogToConsole()
            .WithTransactionPerScript()
            .Build();

        var result = upgrader.PerformUpgrade();
        if (!result.Successful)
        {
            _logger.LogCritical(result.Error, "DbUp migration failed at script {Script}",
                result.ErrorScript?.Name);
            throw new InvalidOperationException("DbUp migration failed.", result.Error);
        }

        _logger.LogInformation("DbUp migration completed. {Count} script(s) applied.",
            result.Scripts.Count());
        return Task.FromResult(result);
    }
}
