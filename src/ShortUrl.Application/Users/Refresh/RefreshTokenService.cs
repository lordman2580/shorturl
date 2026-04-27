using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Application.Abstractions.Security;
using ShortUrl.Application.Common;
using ShortUrl.Domain.Constants;
using ShortUrl.Domain.Enums;

namespace ShortUrl.Application.Users.Refresh;

/// <summary>
/// Refresh token rotation flow (P3-Sec-09):
/// 1. Validate the presented refresh token (revokes-and-fails if it was already used).
/// 2. Re-sign a new short-lived access JWT for the user.
/// 3. Issue a new refresh token (already done inside ValidateAndRotateAsync).
/// </summary>
public sealed class RefreshTokenService : IRefreshTokenService
{
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IJwtTokenGenerator _jwt;

    public RefreshTokenService(IRefreshTokenRepository refreshTokens, IJwtTokenGenerator jwt)
    {
        _refreshTokens = refreshTokens;
        _jwt = jwt;
    }

    public async Task<Result<RefreshTokenResult>> HandleAsync(RefreshTokenCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.RefreshToken))
        {
            return Error.Unauthorized("Auth.RefreshTokenMissing", "Refresh token missing.");
        }

        var rotation = await _refreshTokens.ValidateAndRotateAsync(command.RefreshToken, ct).ConfigureAwait(false);
        if (rotation is null)
        {
            return Error.Unauthorized("Auth.RefreshTokenInvalid",
                "Refresh token is invalid, expired, or already used.");
        }

        UserRole role;
        try
        {
            role = RoleConstants.FromId(rotation.User.RoleId);
        }
        catch (ArgumentException)
        {
            return Error.Unexpected("Auth.UnknownRole", "User role unrecognized.");
        }

        var access = _jwt.Generate(rotation.User.Id, rotation.User.Email, role);

        return new RefreshTokenResult(
            access.AccessToken,
            access.ExpiresAt,
            RoleConstants.NameOf(role),
            rotation.NewToken.PlainToken,
            rotation.NewToken.ExpiresAt);
    }
}
