using ShortUrl.Application.Abstractions.Caching;
using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Application.Abstractions.Security;
using ShortUrl.Application.Common;

namespace ShortUrl.Application.ShortLinks.Delete;

public sealed class DeleteShortLinkService : IDeleteShortLinkService
{
    private readonly IShortLinkRepository _links;
    private readonly IShortLinkCache _cache;
    private readonly ICurrentUserContext _ctx;

    public DeleteShortLinkService(
        IShortLinkRepository links,
        IShortLinkCache cache,
        ICurrentUserContext ctx)
    {
        _links = links;
        _cache = cache;
        _ctx = ctx;
    }

    public async Task<Result> DeleteAsync(string code, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return Result.Failure(Error.NotFound("ShortLink.NotFound", "Short link not found."));
        }
        if (!_ctx.IsAuthenticated)
        {
            return Result.Failure(Error.Unauthorized("Auth.Required", "Authentication required."));
        }

        var link = await _links.GetByCodeAsync(code, ct).ConfigureAwait(false);
        if (link is null)
        {
            return Result.Failure(Error.NotFound("ShortLink.NotFound", "Short link not found."));
        }

        var isOwner = link.OwnerId.HasValue && link.OwnerId.Value == _ctx.UserId;
        if (!_ctx.IsAdmin && !isOwner)
        {
            return Result.Failure(Error.Forbidden("ShortLink.Forbidden", "You don't own this link."));
        }

        var deleted = await _links.DeleteAsync(code, ct).ConfigureAwait(false);
        if (!deleted)
        {
            // Lost race with another delete — treat as not-found rather than 500.
            return Result.Failure(Error.NotFound("ShortLink.NotFound", "Short link not found."));
        }

        // Cache invalidation is best-effort; staleness is bounded by cache TTL.
        try
        {
            await _cache.RemoveAsync(code, ct).ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Cache layer logs + cools down internally.
        }

        return Result.Success();
    }
}
