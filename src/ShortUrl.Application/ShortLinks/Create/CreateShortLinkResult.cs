namespace ShortUrl.Application.ShortLinks.Create;

public sealed record CreateShortLinkResult(
    string Code,
    string OriginalUrl,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt);
