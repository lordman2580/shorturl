using ShortUrl.Application.Common;
using ShortUrl.Application.Users.Refresh;

namespace ShortUrl.Api.Endpoints.Auth;

/// <summary>
/// POST /auth/refresh — exchange a refresh token for a fresh access + refresh pair.
/// The old refresh token is revoked atomically (rotation). Replay of an already-
/// revoked token revokes ALL of the user's refresh tokens (probable theft).
/// </summary>
public sealed class RefreshTokenEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/auth/refresh", Handle)
           .WithName("RefreshToken")
           .AllowAnonymous();
    }

    private static async Task<IResult> Handle(
        RefreshTokenCommand command,
        IRefreshTokenService service,
        CancellationToken ct)
    {
        var result = await service.HandleAsync(command, ct).ConfigureAwait(false);
        return result.IsSuccess
            ? Results.Ok(result.Value)
            : Results.Problem(
                statusCode: result.Error.Type == ErrorType.Unauthorized ? 401 : 500,
                title: result.Error.Code,
                detail: result.Error.Message);
    }
}
