using ShortUrl.Domain.Errors;

namespace ShortUrl.Domain.ValueObjects;

/// <summary>
/// Original URL with scheme + length validation. Once constructed
/// the value is guaranteed http(s), within length limit, and parseable.
/// </summary>
public readonly record struct OriginalUrl
{
    public const int MaxLength = 2048;

    public string Value { get; }

    private OriginalUrl(string value) => Value = value;

    public static OriginalUrl Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException(DomainErrors.OriginalUrl.Empty, nameof(value));

        if (value.Length > MaxLength)
            throw new ArgumentException(DomainErrors.OriginalUrl.TooLong, nameof(value));

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
            throw new ArgumentException(DomainErrors.OriginalUrl.Malformed, nameof(value));

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            throw new ArgumentException(DomainErrors.OriginalUrl.InvalidScheme, nameof(value));

        return new OriginalUrl(value);
    }

    public override string ToString() => Value;

    public static implicit operator string(OriginalUrl url) => url.Value;
}
