using ShortUrl.Application.Common;

namespace ShortUrl.Application.ShortLinks.Delete;

public interface IDeleteShortLinkService
{
    Task<Result> DeleteAsync(string code, CancellationToken ct);
}
