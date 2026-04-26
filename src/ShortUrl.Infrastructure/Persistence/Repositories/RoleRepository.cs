using Dapper;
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

    private const string SelectColumns = """
        id            AS Id,
        name          AS Name,
        display_name  AS DisplayName,
        created_at    AS CreatedAt
        """;

    public async Task<Role?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        await _uow.EnsureConnectionAsync(ct).ConfigureAwait(false);
        const string sql = $"SELECT {SelectColumns} FROM roles WHERE id = @id";
        var cmd = new CommandDefinition(sql, new { id },
            transaction: _uow.Transaction, cancellationToken: ct);
        return await _uow.Connection.QuerySingleOrDefaultAsync<Role>(cmd).ConfigureAwait(false);
    }

    public async Task<Role?> GetByNameAsync(string name, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        await _uow.EnsureConnectionAsync(ct).ConfigureAwait(false);
        const string sql = $"SELECT {SelectColumns} FROM roles WHERE name = @name";
        var cmd = new CommandDefinition(sql, new { name },
            transaction: _uow.Transaction, cancellationToken: ct);
        return await _uow.Connection.QuerySingleOrDefaultAsync<Role>(cmd).ConfigureAwait(false);
    }
}
