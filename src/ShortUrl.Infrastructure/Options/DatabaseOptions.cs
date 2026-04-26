using System.ComponentModel.DataAnnotations;

namespace ShortUrl.Infrastructure.Options;

public sealed class DatabaseOptions
{
    public const string Section = "Database";

    [Required]
    public string ConnectionString { get; init; } = SecretsOptions.PlaceholderToken;

    /// <summary>Whether DbUp should run on startup.</summary>
    public bool RunMigrationsOnStartup { get; init; } = true;
}
