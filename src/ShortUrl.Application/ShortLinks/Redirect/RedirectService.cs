using ShortUrl.Application.Common;

namespace ShortUrl.Application.ShortLinks.Redirect;

public sealed class RedirectService : IRedirectService
{
    public Task<Result<RedirectResolution>> ResolveAsync(string code, string? clientIp, string? userAgent, CancellationToken ct)
        => throw new NotImplementedException("P1");
}
