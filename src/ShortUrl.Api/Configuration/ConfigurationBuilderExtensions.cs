using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using ShortUrl.Application.Abstractions.Security;
using ShortUrl.Infrastructure.Options;
using ShortUrl.Infrastructure.Security;

namespace ShortUrl.Api.Configuration;

public static class ConfigurationBuilderExtensions
{
    /// <summary>
    /// Wraps the existing configuration with an "enc:" decrypting layer.
    /// The protector is built lazily so it can read non-encrypted config
    /// (e.g. the env var name) before being invoked.
    /// </summary>
    public static IConfigurationBuilder AddEncryptedConfiguration(this IConfigurationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return EncryptedConfigurationBuilderExtensions.AddEncryptedConfiguration(builder, () =>
        {
            // Build a private snapshot excluding our own source so the protector can
            // read SecretsOptions without recursing into encrypted-value lookup.
            var privateBuilder = new ConfigurationBuilder();
            foreach (var src in builder.Sources)
            {
                if (src is EncryptedConfigurationSource) continue;
                privateBuilder.Add(src);
            }
            var snapshot = privateBuilder.Build();
            var section = snapshot.GetSection(SecretsOptions.Section);
            var opts = section.Get<SecretsOptions>() ?? new SecretsOptions();
            var optionsWrapper = Options.Create(opts);
            return new AesSecretProtector(optionsWrapper);
        });
    }
}
