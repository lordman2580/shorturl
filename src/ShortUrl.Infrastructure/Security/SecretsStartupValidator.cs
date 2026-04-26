using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ShortUrl.Infrastructure.Options;

namespace ShortUrl.Infrastructure.Security;

/// <summary>
/// Walks the entire configuration tree at startup; if any value still equals
/// the placeholder token (<see cref="SecretsOptions.PlaceholderToken"/>), it
/// terminates the process to prevent a misconfigured prod boot.
/// </summary>
public sealed class SecretsStartupValidator : IHostedService
{
    private readonly IConfiguration _config;
    private readonly ILogger<SecretsStartupValidator> _logger;

    public SecretsStartupValidator(IConfiguration config, ILogger<SecretsStartupValidator> logger)
    {
        _config = config;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var leaks = new List<string>();
        WalkSection(_config, string.Empty, leaks);

        if (leaks.Count > 0)
        {
            var msg = "Secrets validation failed: the following keys still contain the placeholder " +
                      $"'{SecretsOptions.PlaceholderToken}'. Set them via User Secrets, environment variables, " +
                      $"or 'enc:' values before starting the app:\n  - {string.Join("\n  - ", leaks)}";
            _logger.LogCritical("{Message}", msg);
            Environment.FailFast(msg);
        }
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static void WalkSection(IConfiguration section, string prefix, List<string> leaks)
    {
        foreach (var child in section.GetChildren())
        {
            var path = string.IsNullOrEmpty(prefix) ? child.Key : $"{prefix}:{child.Key}";
            if (child.Value is not null)
            {
                if (string.Equals(child.Value, SecretsOptions.PlaceholderToken, StringComparison.Ordinal))
                {
                    leaks.Add(path);
                }
            }
            else
            {
                WalkSection(child, path, leaks);
            }
        }
    }
}
