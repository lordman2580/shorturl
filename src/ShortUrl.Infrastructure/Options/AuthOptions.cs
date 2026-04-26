using System.ComponentModel.DataAnnotations;

namespace ShortUrl.Infrastructure.Options;

public sealed class AuthOptions
{
    public const string Section = "Auth";

    [Required] public string Issuer { get; init; } = "shorturl-api";
    [Required] public string Audience { get; init; } = "shorturl-web";

    /// <summary>Base64-encoded HMAC SHA-256 signing key (>= 32 bytes).</summary>
    [Required] public string SigningKey { get; init; } = SecretsOptions.PlaceholderToken;

    [Required] public string GoogleClientId { get; init; } = SecretsOptions.PlaceholderToken;
    [Required] public string GoogleClientSecret { get; init; } = SecretsOptions.PlaceholderToken;

    [Range(60, 86_400)] public int AccessTokenLifetimeSeconds { get; init; } = 3600;
}
