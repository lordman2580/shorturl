using ShortUrl.Application.Common;

namespace ShortUrl.Application.ShortLinks.Stats;

public interface IStatsService
{
    Task<Result<ShortLinkStats>> GetAsync(string code, CancellationToken ct);
}
