using ShortUrl.Application.Common;

namespace ShortUrl.Application.Users.Refresh;

public interface IRefreshTokenService
{
    Task<Result<RefreshTokenResult>> HandleAsync(RefreshTokenCommand command, CancellationToken ct);
}
