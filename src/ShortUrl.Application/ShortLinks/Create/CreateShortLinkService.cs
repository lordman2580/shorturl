using ShortUrl.Application.Abstractions.Caching;
using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Application.Abstractions.Security;
using ShortUrl.Application.Abstractions.ShortCodeGenerator;
using ShortUrl.Application.Abstractions.Time;
using ShortUrl.Application.Common;
using ShortUrl.Domain.Entities;
using ShortUrl.Domain.ValueObjects;

namespace ShortUrl.Application.ShortLinks.Create;

public sealed class CreateShortLinkService : ICreateShortLinkService
{
    private readonly IUnitOfWork _uow;
    private readonly IShortLinkRepository _links;
    private readonly IShortCodeGenerator _generator;
    private readonly IShortLinkCache _cache;
    private readonly ICurrentUserContext _ctx;
    private readonly IDateTimeProvider _clock;

    public CreateShortLinkService(
        IUnitOfWork uow,
        IShortLinkRepository links,
        IShortCodeGenerator generator,
        IShortLinkCache cache,
        ICurrentUserContext ctx,
        IDateTimeProvider clock)
    {
        _uow = uow;
        _links = links;
        _generator = generator;
        _cache = cache;
        _ctx = ctx;
        _clock = clock;
    }

    public async Task<Result<CreateShortLinkResult>> CreateAsync(
        CreateShortLinkCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);

        OriginalUrl url;
        try
        {
            url = OriginalUrl.Create(command.OriginalUrl);
        }
        catch (ArgumentException ex)
        {
            return Error.Validation("ShortLink.InvalidUrl", ex.Message);
        }

        ShortCode code;
        var isCustom = false;
        if (!string.IsNullOrWhiteSpace(command.CustomAlias))
        {
            try
            {
                code = ShortCode.Create(command.CustomAlias);
            }
            catch (ArgumentException ex)
            {
                return Error.Validation("ShortLink.InvalidAlias", ex.Message);
            }
            isCustom = true;

            // Pre-check (race-window narrowed by tx + UNIQUE backstop in repo).
            var existing = await _links.GetByCodeAsync(code.Value, ct).ConfigureAwait(false);
            if (existing is not null)
            {
                return Error.Conflict("ShortLink.AliasTaken", $"Alias '{code.Value}' is already in use.");
            }
        }
        else
        {
            // Generated code path: nextval'd inside the same tx so retries are clean.
            code = default;
        }

        await _uow.BeginAsync(ct).ConfigureAwait(false);
        try
        {
            if (!isCustom)
            {
                code = await _generator.GenerateAsync(_uow, ct).ConfigureAwait(false);
            }

            var entity = new ShortLink
            {
                Id = Guid.NewGuid(),
                Code = code.Value,
                OriginalUrl = url.Value,
                OwnerId = _ctx.UserId,
                IsCustom = isCustom,
                ExpiresAt = command.ExpiresAt,
                CreatedAt = _clock.UtcNow
            };

            await _links.AddAsync(entity, ct).ConfigureAwait(false);
            await _uow.CommitAsync(ct).ConfigureAwait(false);

            // Best-effort cache prime — failure must not fail the create.
            try
            {
                await _cache.SetAsync(entity.Code,
                    new CachedShortLink(entity.Id, entity.OriginalUrl), ct).ConfigureAwait(false);
            }
            catch (Exception)
            {
                // Cache layer already logs + cools down; swallow to keep create idempotent.
            }

            return new CreateShortLinkResult(entity.Code, entity.OriginalUrl, entity.CreatedAt, entity.ExpiresAt);
        }
        catch (DuplicateShortCodeException ex)
        {
            await _uow.RollbackAsync(ct).ConfigureAwait(false);
            return Error.Conflict("ShortLink.AliasTaken", $"Alias '{ex.Code}' is already in use.");
        }
        catch
        {
            await _uow.RollbackAsync(ct).ConfigureAwait(false);
            throw;
        }
    }
}
