namespace ShortUrl.Domain.Errors;

/// <summary>Static catalogue of domain-level error codes/messages.</summary>
public static class DomainErrors
{
    public static class ShortCode
    {
        public const string EmptyCode = "ShortCode.Empty";
        public const string TooLong = "ShortCode.TooLong";
        public const string InvalidChars = "ShortCode.InvalidChars";
    }

    public static class OriginalUrl
    {
        public const string Empty = "OriginalUrl.Empty";
        public const string TooLong = "OriginalUrl.TooLong";
        public const string InvalidScheme = "OriginalUrl.InvalidScheme";
        public const string Malformed = "OriginalUrl.Malformed";
    }
}
