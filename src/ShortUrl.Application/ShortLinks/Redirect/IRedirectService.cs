using ShortUrl.Application.Common;

namespace ShortUrl.Application.ShortLinks.Redirect;

public interface IRedirectService
{
    Task<Result<RedirectResolution>> ResolveAsync(string code, string? clientIp, string? userAgent, CancellationToken ct);
}
