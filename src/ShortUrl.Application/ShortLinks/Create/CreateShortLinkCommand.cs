namespace ShortUrl.Application.ShortLinks.Create;

public sealed record CreateShortLinkCommand(
    string OriginalUrl,
    string? CustomAlias,
    DateTimeOffset? ExpiresAt);
