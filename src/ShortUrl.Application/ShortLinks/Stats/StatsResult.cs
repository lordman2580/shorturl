namespace ShortUrl.Application.ShortLinks.Stats;

public sealed record ShortLinkStats(
    string Code,
    int TotalClicks,
    int LastHourClicks,
    int LastDayClicks);
