using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Domain.Entities;

namespace ShortUrl.Infrastructure.Persistence.Repositories;

public sealed class ShortLinkRepository : IShortLinkRepository
{
    private readonly IUnitOfWork _uow;

    public ShortLinkRepository(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public Task<ShortLink?> GetByCodeAsync(string code, CancellationToken ct)
        => throw new NotImplementedException("P1");

    public Task AddAsync(ShortLink link, CancellationToken ct)
        => throw new NotImplementedException("P1");

    public Task<bool> DeleteAsync(string code, CancellationToken ct)
        => throw new NotImplementedException("P1");

    public Task<int> CountByOwnerAsync(Guid ownerId, CancellationToken ct)
        => throw new NotImplementedException("P1");
}
