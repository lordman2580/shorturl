using Microsoft.Extensions.Configuration;
using ShortUrl.Application.Abstractions.Security;

namespace ShortUrl.Infrastructure.Security;

public sealed class EncryptedConfigurationSource : IConfigurationSource
{
    public required IConfigurationRoot Inner { get; init; }
    public required Func<ISecretProtector> ProtectorFactory { get; init; }

    public IConfigurationProvider Build(IConfigurationBuilder builder)
        => new EncryptedConfigurationProvider(Inner, ProtectorFactory);
}

public static class EncryptedConfigurationBuilderExtensions
{
    /// <summary>
    /// Adds an "enc:"-aware decryption layer over the existing builder's sources.
    /// The factory builds an <see cref="ISecretProtector"/> on first decryption,
    /// allowing the protector to read configuration that's NOT encrypted (key env var name).
    /// </summary>
    public static IConfigurationBuilder AddEncryptedConfiguration(
        this IConfigurationBuilder builder,
        Func<ISecretProtector> protectorFactory)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(protectorFactory);

        // IMPORTANT: WebApplicationBuilder.Configuration is a ConfigurationManager
        // whose Build() returns itself. We must build a *separate* IConfigurationRoot
        // from the current sources so our provider doesn't recursively query itself.
        var privateBuilder = new ConfigurationBuilder();
        foreach (var src in builder.Sources)
        {
            privateBuilder.Add(src);
        }
        var snapshot = privateBuilder.Build();

        builder.Add(new EncryptedConfigurationSource
        {
            Inner = snapshot,
            ProtectorFactory = protectorFactory
        });
        return builder;
    }
}
