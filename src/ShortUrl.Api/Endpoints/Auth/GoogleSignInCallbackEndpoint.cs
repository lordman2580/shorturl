using ShortUrl.Application.Users.SignIn;

namespace ShortUrl.Api.Endpoints.Auth;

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
        // P1: extract subject/email from authenticated principal supplied by
        // Google OAuth handler, then call service.HandleAsync(...).
        // P0 stub returns 501.
        var subject = http.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        var email = http.User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
        var result = await service.HandleAsync(new GoogleSignInCommand(subject, email), ct);
        return result.ToHttpResult();
    }
}
