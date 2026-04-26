using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Domain.Entities;

namespace ShortUrl.Infrastructure.Persistence.Repositories;

public sealed class ClickEventRepository : IClickEventRepository
{
    private readonly IUnitOfWork _uow;

    public ClickEventRepository(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public Task BulkInsertAsync(IReadOnlyCollection<ClickEvent> events, CancellationToken ct)
        => throw new NotImplementedException("P1");

    public Task<int> CountByShortLinkAsync(Guid shortLinkId, DateTimeOffset since, CancellationToken ct)
        => throw new NotImplementedException("P1");
}
