using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Domain.Entities;

namespace ShortUrl.Infrastructure.Persistence.Repositories;

public sealed class RoleRepository : IRoleRepository
{
    private readonly IUnitOfWork _uow;

    public RoleRepository(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public Task<Role?> GetByIdAsync(Guid id, CancellationToken ct)
        => throw new NotImplementedException("P1");

    public Task<Role?> GetByNameAsync(string name, CancellationToken ct)
        => throw new NotImplementedException("P1");
}
