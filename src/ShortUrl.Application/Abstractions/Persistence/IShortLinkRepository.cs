using ShortUrl.Domain.Entities;

namespace ShortUrl.Application.Abstractions.Persistence;

public interface IShortLinkRepository
{
    Task<ShortLink?> GetByCodeAsync(string code, CancellationToken ct);
    Task AddAsync(ShortLink link, CancellationToken ct);
    Task<bool> DeleteAsync(string code, CancellationToken ct);
    Task<int> CountByOwnerAsync(Guid ownerId, CancellationToken ct);
}
