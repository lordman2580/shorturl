using Dapper;
using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Application.Abstractions.ShortCodeGenerator;
using ShortUrl.Domain.ValueObjects;

namespace ShortUrl.Infrastructure.ShortCodeGeneration;

/// <summary>
/// Generates next code via PostgreSQL <c>nextval('short_link_seq')</c> +
/// Base62 encoding (see <see cref="ShortCode.FromBase62(long)"/>).
///
/// Singleton-safe: takes the per-request <see cref="IUnitOfWork"/> as a
/// method argument rather than constructor injection.
/// </summary>
public sealed class Base62ShortCodeGenerator : IShortCodeGenerator
{
    public async Task<ShortCode> GenerateAsync(IUnitOfWork uow, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(uow);

        await uow.EnsureConnectionAsync(ct).ConfigureAwait(false);
        const string sql = "SELECT nextval('short_link_seq')";
        var cmd = new CommandDefinition(sql,
            transaction: uow.Transaction, cancellationToken: ct);
        var next = await uow.Connection.ExecuteScalarAsync<long>(cmd).ConfigureAwait(false);
        return ShortCode.FromBase62(next);
    }
}
