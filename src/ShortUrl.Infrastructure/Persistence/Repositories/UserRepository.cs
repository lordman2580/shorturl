using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Domain.Entities;
using ShortUrl.Domain.Enums;

namespace ShortUrl.Infrastructure.Persistence.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly IUnitOfWork _uow;

    public UserRepository(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public Task<User> UpsertAsync(string provider, string subject, string? email, UserRole defaultRole, CancellationToken ct)
        => throw new NotImplementedException("P1");

    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct)
        => throw new NotImplementedException("P1");
}
