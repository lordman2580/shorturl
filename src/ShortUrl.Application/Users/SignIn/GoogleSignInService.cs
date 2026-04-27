using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Application.Abstractions.Security;
using ShortUrl.Application.Common;
using ShortUrl.Domain.Constants;
using ShortUrl.Domain.Enums;

namespace ShortUrl.Application.Users.SignIn;

public sealed class GoogleSignInService : IGoogleSignInService
{
    private const string GoogleProvider = "google";

    private readonly IUserRepository _users;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IJwtTokenGenerator _jwt;

    public GoogleSignInService(
        IUserRepository users,
        IRefreshTokenRepository refreshTokens,
        IJwtTokenGenerator jwt)
    {
        _users = users;
        _refreshTokens = refreshTokens;
        _jwt = jwt;
    }

    public async Task<Result<GoogleSignInResult>> HandleAsync(GoogleSignInCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.Subject))
        {
            return Error.Unauthorized("Auth.NoSubject", "Google subject claim missing.");
        }

        // Idempotent — first sign-in inserts as FreeUser; subsequent sign-ins
        // keep the existing role (Admin/PaidUser stay put).
        var user = await _users.UpsertAsync(
            GoogleProvider, command.Subject, command.Email, UserRole.FreeUser, ct)
            .ConfigureAwait(false);

        UserRole role;
        try
        {
            role = RoleConstants.FromId(user.RoleId);
        }
        catch (ArgumentException)
        {
            // Stored role_id doesn't match any of our three known roles —
            // schema corrupted or migration drift. Fail closed.
            return Error.Unexpected("Auth.UnknownRole", "User role unrecognized.");
        }

        var access = _jwt.Generate(user.Id, user.Email, role);

        // P3-Sec-09: pair the short-lived access token with a rotating refresh token.
        // Refresh lifetime is owned by the repository (Auth:RefreshTokenLifetimeSeconds).
        var refresh = await _refreshTokens.IssueAsync(user.Id, ct).ConfigureAwait(false);

        return new GoogleSignInResult(
            access.AccessToken,
            access.ExpiresAt,
            RoleConstants.NameOf(role),
            refresh.PlainToken,
            refresh.ExpiresAt);
    }
}
