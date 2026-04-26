using ShortUrl.Api.Endpoints;
using ShortUrl.Api.Filters;
using ShortUrl.Application.ShortLinks.Create;

namespace ShortUrl.Api.Endpoints.ShortLinks;

public sealed class CreateShortLinkEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/links", Handle)
           .AddEndpointFilter<ValidationFilter<CreateShortLinkCommand>>()
           .AddEndpointFilter<CreateLinkRateLimitFilter>()
           .WithName("CreateShortLink");
    }

    private static async Task<IResult> Handle(
        CreateShortLinkCommand command,
        ICreateShortLinkService service,
        HttpContext http,
        CancellationToken ct)
    {
        var result = await service.CreateAsync(command, ct);
        if (!result.IsSuccess)
        {
            return result.ToHttpResult();
        }

        // Project to a response that carries the absolute short URL. Building
        // it from HttpRequest keeps the service HTTP-agnostic; for prod behind
        // a reverse proxy / CF Workers, wire UseForwardedHeaders so Host
        // reflects the public domain rather than the origin.
        var value = result.Value!;
        var absolute = $"{http.Request.Scheme}://{http.Request.Host}/{value.Code}";
        var enriched = value with { ShortUrl = absolute };
        return Results.Created(absolute, enriched);
    }
}
