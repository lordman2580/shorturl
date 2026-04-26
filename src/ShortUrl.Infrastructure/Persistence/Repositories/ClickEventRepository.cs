using Dapper;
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

    /// <summary>
    /// Single round-trip bulk insert via PostgreSQL <c>unnest()</c>. We pass
    /// six parallel arrays (one per column) and zip them in SQL — strictly
    /// parameterized, no per-row ExecuteAsync loop.
    /// </summary>
    public async Task BulkInsertAsync(IReadOnlyCollection<ClickEvent> events, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(events);
        if (events.Count == 0) return;

        await _uow.EnsureConnectionAsync(ct).ConfigureAwait(false);

        var ids = new Guid[events.Count];
        var links = new Guid[events.Count];
        var occs = new DateTime[events.Count];
        var ips = new string?[events.Count];
        var uas = new string?[events.Count];
        var refs = new string?[events.Count];

        var i = 0;
        foreach (var e in events)
        {
            ids[i] = e.Id == Guid.Empty ? Guid.NewGuid() : e.Id;
            links[i] = e.ShortLinkId;
            occs[i] = e.OccurredAt.UtcDateTime;
            ips[i] = e.Ip;
            uas[i] = e.UserAgent;
            refs[i] = e.Referer;
            i++;
        }

        const string sql = """
            INSERT INTO click_events (id, short_link_id, occurred_at, ip, user_agent, referer)
            SELECT id, sl_id, occ, ip, ua, ref
            FROM unnest(@ids::uuid[], @links::uuid[], @occs::timestamptz[],
                        @ips::text[], @uas::text[], @refs::text[])
                AS t(id, sl_id, occ, ip, ua, ref)
            """;

        var cmd = new CommandDefinition(sql,
            new { ids, links, occs, ips, uas, refs },
            transaction: _uow.Transaction,
            cancellationToken: ct);
        await _uow.Connection.ExecuteAsync(cmd).ConfigureAwait(false);
    }

    public async Task<int> CountByShortLinkAsync(Guid shortLinkId, DateTimeOffset since, CancellationToken ct)
    {
        await _uow.EnsureConnectionAsync(ct).ConfigureAwait(false);
        const string sql = """
            SELECT COUNT(*) FROM click_events
            WHERE short_link_id = @shortLinkId AND occurred_at >= @since
            """;
        var cmd = new CommandDefinition(sql,
            new { shortLinkId, since = since.UtcDateTime },
            transaction: _uow.Transaction,
            cancellationToken: ct);
        return await _uow.Connection.ExecuteScalarAsync<int>(cmd).ConfigureAwait(false);
    }
}
