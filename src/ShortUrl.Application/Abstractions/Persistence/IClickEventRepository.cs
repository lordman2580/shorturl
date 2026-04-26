using ShortUrl.Domain.Entities;

namespace ShortUrl.Application.Abstractions.Persistence;

public interface IClickEventRepository
{
    Task BulkInsertAsync(IReadOnlyCollection<ClickEvent> events, CancellationToken ct);
    Task<int> CountByShortLinkAsync(Guid shortLinkId, DateTimeOffset since, CancellationToken ct);
}
