using System.ComponentModel.DataAnnotations;

namespace ShortUrl.Infrastructure.Options;

public sealed class RedisOptions
{
    public const string Section = "Redis";

    [Required]
    public string ConnectionString { get; init; } = SecretsOptions.PlaceholderToken;
}
