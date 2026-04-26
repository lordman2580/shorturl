using ShortUrl.Application.Common;

namespace ShortUrl.Application.ShortLinks.Create;

public interface ICreateShortLinkService
{
    Task<Result<CreateShortLinkResult>> CreateAsync(CreateShortLinkCommand command, CancellationToken ct);
}
