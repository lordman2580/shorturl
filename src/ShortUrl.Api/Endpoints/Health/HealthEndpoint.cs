namespace ShortUrl.Api.Endpoints.Health;

public sealed class HealthEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
           .WithName("Health")
           .AllowAnonymous();

        app.MapGet("/health/live", () => Results.Ok(new { status = "live" }))
           .WithName("HealthLive")
           .AllowAnonymous();

        app.MapGet("/health/ready", () => Results.Ok(new { status = "ready" }))
           .WithName("HealthReady")
           .AllowAnonymous();
    }
}
