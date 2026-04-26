using System.Text;
using ShortUrl.Domain.Errors;

namespace ShortUrl.Domain.ValueObjects;

/// <summary>
/// Base62 encoded short code. Construction validates format; once
/// constructed the value is guaranteed valid.
/// </summary>
public readonly record struct ShortCode
{
    public const int MaxLength = 16;
    private const string Base62Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

    public string Value { get; }

    private ShortCode(string value) => Value = value;

    public static ShortCode Create(string value)
    {
        if (string.IsNullOrEmpty(value))
            throw new ArgumentException(DomainErrors.ShortCode.EmptyCode, nameof(value));

        if (value.Length > MaxLength)
            throw new ArgumentException(DomainErrors.ShortCode.TooLong, nameof(value));

        foreach (var c in value)
        {
            if (Base62Alphabet.IndexOf(c) < 0)
                throw new ArgumentException(DomainErrors.ShortCode.InvalidChars, nameof(value));
        }

        return new ShortCode(value);
    }

    public static ShortCode FromBase62(long id)
    {
        if (id < 0)
            throw new ArgumentOutOfRangeException(nameof(id), "id must be non-negative");

        if (id == 0)
            return new ShortCode("0");

        var sb = new StringBuilder();
        var n = id;
        while (n > 0)
        {
            sb.Insert(0, Base62Alphabet[(int)(n % 62)]);
            n /= 62;
        }
        return new ShortCode(sb.ToString());
    }

    public override string ToString() => Value;

    public static implicit operator string(ShortCode code) => code.Value;
}
