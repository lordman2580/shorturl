namespace ShortUrl.Application.ShortLinks.Create;

/// <summary>
/// Service-layer result. <see cref="ShortUrl"/> is filled by the API layer
/// from <c>HttpRequest.Scheme/Host</c>; the service stays HTTP-agnostic.
/// </summary>
public sealed record CreateShortLinkResult(
    string Code,
    string OriginalUrl,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt,
    string? ShortUrl = null);
