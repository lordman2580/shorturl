namespace ShortUrl.Infrastructure.Caching;

internal static class CacheKeys
{
    public static string ShortLink(string code) => $"shorturl:link:{code}";
}
