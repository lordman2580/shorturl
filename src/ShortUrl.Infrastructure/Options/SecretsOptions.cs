using System.ComponentModel.DataAnnotations;

namespace ShortUrl.Infrastructure.Options;

public sealed class SecretsOptions
{
    public const string Section = "Secrets";

    /// <summary>
    /// Placeholder string used in appsettings.json. The startup validator
    /// fails fast if any string option value still equals this token.
    /// </summary>
    public const string PlaceholderToken = "__SET_VIA_USER_SECRETS__";

    /// <summary>
    /// Environment variable name holding the base64 32-byte AES key
    /// for the EncryptedConfigurationProvider.
    /// </summary>
    [Required]
    public string KeyEnvironmentVariable { get; init; } = "SHORTURL_SECRET_KEY";

    /// <summary>
    /// Whether "enc:" decryption is mandatory. False during dev/tests.
    /// </summary>
    public bool RequireEncryption { get; init; }
}
