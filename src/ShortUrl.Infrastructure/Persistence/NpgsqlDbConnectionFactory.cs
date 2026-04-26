using System.Data.Common;
using Microsoft.Extensions.Options;
using Npgsql;
using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Infrastructure.Options;

namespace ShortUrl.Infrastructure.Persistence;

public sealed class NpgsqlDbConnectionFactory : IDbConnectionFactory
{
    private readonly DatabaseOptions _opts;

    public NpgsqlDbConnectionFactory(IOptions<DatabaseOptions> opts)
    {
        _opts = opts.Value;
    }

    public async Task<DbConnection> CreateOpenConnectionAsync(CancellationToken ct)
    {
        var conn = new NpgsqlConnection(_opts.ConnectionString);
        await conn.OpenAsync(ct).ConfigureAwait(false);
        return conn;
    }
}
