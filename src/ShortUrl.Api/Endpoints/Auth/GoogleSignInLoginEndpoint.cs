using Microsoft.AspNetCore.Authentication;

namespace ShortUrl.Api.Endpoints.Auth;

/// <summary>
/// Entry point that triggers the Google OAuth challenge. Browser hits
/// <c>/auth/google/login</c>, ASP.NET Core redirects to Google consent,
/// Google handler returns to <c>/signin-google</c> (its own callback),
/// then re-redirects here-set <c>RedirectUri</c> = <c>/auth/google/callback</c>.
/// </summary>
public sealed class GoogleSignInLoginEndpoint : IEndpoint
{
    private static readonly string[] GoogleSchemes = ["Google"];

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/auth/google/login", (HttpContext http) =>
            {
                var props = new AuthenticationProperties
                {
                    RedirectUri = "/auth/google/callback"
                };
                return Results.Challenge(props, GoogleSchemes);
            })
            .WithName("GoogleSignInLogin")
            .AllowAnonymous();
    }
}
