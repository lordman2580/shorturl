using Microsoft.Extensions.Configuration;
using ShortUrl.Application.Abstractions.Security;

namespace ShortUrl.Infrastructure.Security;

/// <summary>
/// Decorates an inner <see cref="IConfigurationRoot"/>: when a value starts
/// with "enc:" the rest is base64 ciphertext, decrypted lazily by the
/// supplied <see cref="ISecretProtector"/> on each Get.
/// </summary>
public sealed class EncryptedConfigurationProvider : ConfigurationProvider
{
    private const string EncPrefix = "enc:";
    private readonly IConfigurationRoot _inner;
    private readonly Lazy<ISecretProtector> _protector;

    public EncryptedConfigurationProvider(IConfigurationRoot inner, Func<ISecretProtector> protectorFactory)
    {
        _inner = inner;
        _protector = new Lazy<ISecretProtector>(protectorFactory);
    }

    public override bool TryGet(string key, out string? value)
    {
        var raw = _inner[key];
        if (raw is null)
        {
            value = null;
            return false;
        }

        if (raw.StartsWith(EncPrefix, StringComparison.Ordinal))
        {
            value = _protector.Value.Unprotect(raw[EncPrefix.Length..]);
            return true;
        }

        value = raw;
        return true;
    }

    public override IEnumerable<string> GetChildKeys(IEnumerable<string> earlierKeys, string? parentPath)
    {
        var section = parentPath is null
            ? _inner.GetChildren()
            : _inner.GetSection(parentPath).GetChildren();

        return section.Select(c => c.Key).Concat(earlierKeys).OrderBy(k => k, StringComparer.OrdinalIgnoreCase);
    }
}
