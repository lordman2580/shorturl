using ShortUrl.Application.Abstractions.Caching;
using ShortUrl.Application.Abstractions.Messaging;
using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Application.Abstractions.Time;
using ShortUrl.Application.Common;
using ShortUrl.Domain.Entities;

namespace ShortUrl.Application.ShortLinks.Redirect;

public sealed class RedirectService : IRedirectService
{
    private readonly IShortLinkCache _cache;
    private readonly IShortLinkRepository _links;
    private readonly IClickEventQueue _clicks;
    private readonly IDateTimeProvider _clock;

    public RedirectService(
        IShortLinkCache cache,
        IShortLinkRepository links,
        IClickEventQueue clicks,
        IDateTimeProvider clock)
    {
        _cache = cache;
        _links = links;
        _clicks = clicks;
        _clock = clock;
    }

    public async Task<Result<RedirectResolution>> ResolveAsync(
        string code, string? clientIp, string? userAgent, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return Error.NotFound("ShortLink.NotFound", "Short link not found.");
        }

        // 1. cache lookup (L1 → L2)
        var cached = await _cache.GetAsync(code, ct).ConfigureAwait(false);
        if (cached is not null)
        {
            EnqueueClick(cached.Id, clientIp, userAgent);
            return new RedirectResolution(cached.OriginalUrl);
        }

        // 2. miss → DB
        var link = await _links.GetByCodeAsync(code, ct).ConfigureAwait(false);
        if (link is null)
        {
            return Error.NotFound("ShortLink.NotFound", "Short link not found.");
        }

        if (link.ExpiresAt is { } exp && exp <= _clock.UtcNow)
        {
            return Error.NotFound("ShortLink.Expired", "Short link has expired.");
        }

        // 3. prime cache + enqueue click event
        await _cache.SetAsync(link.Code, new CachedShortLink(link.Id, link.OriginalUrl), ct).ConfigureAwait(false);
        EnqueueClick(link.Id, clientIp, userAgent);

        return new RedirectResolution(link.OriginalUrl);
    }

    private void EnqueueClick(Guid shortLinkId, string? clientIp, string? userAgent)
    {
        var evt = new ClickEvent
        {
            Id = Guid.NewGuid(),
            ShortLinkId = shortLinkId,
            OccurredAt = _clock.UtcNow,
            Ip = clientIp,
            UserAgent = userAgent,
            Referer = null
        };
        _clicks.TryEnqueue(evt);
    }
}
