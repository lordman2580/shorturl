using ShortUrl.Domain.Entities;

namespace ShortUrl.Application.Abstractions.Persistence;

public interface IRoleRepository
{
    Task<Role?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<Role?> GetByNameAsync(string name, CancellationToken ct);
}
