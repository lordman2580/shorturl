using ShortUrl.Application.Abstractions.Persistence;

namespace ShortUrl.Api.Endpoints.Auth;

/// <summary>
/// POST /auth/logout — revokes the supplied refresh token. Returns 204 even if
/// the token is unknown/already-revoked (avoid leaking valid-token oracle).
///
/// Body: <c>{ "refreshToken": "..." }</c>. Access token is not touched (it's
/// stateless and will expire on its own in &lt; 15 min when production-tuned).
/// </summary>
public sealed class LogoutEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/auth/logout", Handle)
           .WithName("Logout")
           .AllowAnonymous();
    }

    public sealed record LogoutCommand(string RefreshToken);

    private static async Task<IResult> Handle(
        LogoutCommand command,
        IRefreshTokenRepository refreshTokens,
        CancellationToken ct)
    {
        if (command is null || string.IsNullOrWhiteSpace(command.RefreshToken))
        {
            return Results.NoContent();   // No-op rather than reveal payload errors.
        }

        await refreshTokens.RevokeAsync(command.RefreshToken, ct).ConfigureAwait(false);
        return Results.NoContent();
    }
}
