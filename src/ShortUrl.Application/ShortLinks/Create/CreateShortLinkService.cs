using ShortUrl.Application.Common;

namespace ShortUrl.Application.ShortLinks.Create;

public sealed class CreateShortLinkService : ICreateShortLinkService
{
    public Task<Result<CreateShortLinkResult>> CreateAsync(CreateShortLinkCommand command, CancellationToken ct)
        => throw new NotImplementedException("P1");
}
