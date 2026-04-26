using ShortUrl.Application.Common;

namespace ShortUrl.Application.ShortLinks.Stats;

public sealed class StatsService : IStatsService
{
    public Task<Result<ShortLinkStats>> GetAsync(string code, CancellationToken ct)
        => throw new NotImplementedException("P1");
}
