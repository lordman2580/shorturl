using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using ShortUrl.Application.Common;
using ShortUrl.Application.Users.SignIn;

namespace ShortUrl.Api.Endpoints.Auth;

/// <summary>
/// Final step of the OAuth round-trip. We explicitly authenticate against the
/// cookie scheme (where Google handler stashed the external identity) because
/// the API's default scheme is JwtBearer and would not see Google claims.
/// </summary>
public sealed class GoogleSignInCallbackEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/auth/google/callback", Handle)
           .WithName("GoogleSignInCallback")
           .AllowAnonymous();
    }

    private static async Task<IResult> Handle(
        IGoogleSignInService service,
        HttpContext http,
        CancellationToken ct)
    {
        var auth = await http.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme).ConfigureAwait(false);
        if (auth.Principal is null || !auth.Succeeded)
        {
            return Results.Problem(
                statusCode: 401,
                title: "Auth.GoogleNotAuthenticated",
                detail: "Google authentication did not complete; retry /auth/google/login.");
        }

        var subject = auth.Principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var email = auth.Principal.FindFirstValue(ClaimTypes.Email);

        var result = await service.HandleAsync(new GoogleSignInCommand(subject, email), ct).ConfigureAwait(false);

        // Sign out the cookie scheme — JWT is the durable credential from now on.
        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme).ConfigureAwait(false);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : MapAuthError(result.Error);
    }

    private static IResult MapAuthError(Error error) => error.Type switch
    {
        ErrorType.Unauthorized => Results.Problem(statusCode: 401, title: error.Code, detail: error.Message),
        ErrorType.Forbidden => Results.Problem(statusCode: 403, title: error.Code, detail: error.Message),
        _ => Results.Problem(statusCode: 500, title: error.Code, detail: error.Message)
    };
}
