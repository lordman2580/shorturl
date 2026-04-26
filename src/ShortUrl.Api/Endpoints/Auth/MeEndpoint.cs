using ShortUrl.Application.Abstractions.Security;

namespace ShortUrl.Api.Endpoints.Auth;

public sealed class MeEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/auth/me", (ICurrentUserContext ctx) =>
            {
                if (!ctx.IsAuthenticated)
                {
                    return Results.Unauthorized();
                }
                return Results.Ok(new
                {
                    userId = ctx.UserId,
                    email = ctx.Email,
                    role = ctx.Role?.ToString()
                });
            })
           .WithName("Me")
           .RequireAuthorization("Authenticated");
    }
}
