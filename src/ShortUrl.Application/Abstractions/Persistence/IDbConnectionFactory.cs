using System.Data.Common;

namespace ShortUrl.Application.Abstractions.Persistence;

/// <summary>Creates raw open DB connections (no transaction). Per-call, caller disposes.</summary>
public interface IDbConnectionFactory
{
    Task<DbConnection> CreateOpenConnectionAsync(CancellationToken ct);
}
