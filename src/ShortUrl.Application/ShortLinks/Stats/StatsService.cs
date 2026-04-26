using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Application.Abstractions.Security;
using ShortUrl.Application.Abstractions.Time;
using ShortUrl.Application.Common;

namespace ShortUrl.Application.ShortLinks.Stats;

public sealed class StatsService : IStatsService
{
    private readonly IShortLinkRepository _links;
    private readonly IClickEventRepository _clicks;
    private readonly ICurrentUserContext _ctx;
    private readonly IDateTimeProvider _clock;

    public StatsService(
        IShortLinkRepository links,
        IClickEventRepository clicks,
        ICurrentUserContext ctx,
        IDateTimeProvider clock)
    {
        _links = links;
        _clicks = clicks;
        _ctx = ctx;
        _clock = clock;
    }

    public async Task<Result<ShortLinkStats>> GetAsync(string code, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return Error.NotFound("ShortLink.NotFound", "Short link not found.");
        }
        if (!_ctx.IsAuthenticated)
        {
            return Error.Unauthorized("Auth.Required", "Authentication required.");
        }

        var link = await _links.GetByCodeAsync(code, ct).ConfigureAwait(false);
        if (link is null)
        {
            return Error.NotFound("ShortLink.NotFound", "Short link not found.");
        }

        // Owner-only: Admin bypasses; otherwise OwnerId must match the caller.
        var isOwner = link.OwnerId.HasValue && link.OwnerId.Value == _ctx.UserId;
        if (!_ctx.IsAdmin && !isOwner)
        {
            return Error.Forbidden("ShortLink.Forbidden", "You don't own this link.");
        }

        var now = _clock.UtcNow;

        // Sequential queries — same UoW connection cannot run concurrent commands.
        var total = await _clicks
            .CountByShortLinkAsync(link.Id, DateTimeOffset.MinValue, ct)
            .ConfigureAwait(false);
        var lastHour = await _clicks
            .CountByShortLinkAsync(link.Id, now.AddHours(-1), ct)
            .ConfigureAwait(false);
        var lastDay = await _clicks
            .CountByShortLinkAsync(link.Id, now.AddDays(-1), ct)
            .ConfigureAwait(false);

        return new ShortLinkStats(link.Code, total, lastHour, lastDay);
    }
}
