using ShortUrl.Application.ShortLinks.Stats;

namespace ShortUrl.Api.Endpoints.ShortLinks;

public sealed class GetStatsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/links/{code}/stats", Handle)
           .WithName("GetShortLinkStats")
           .RequireAuthorization("Authenticated");
    }

    private static async Task<IResult> Handle(
        string code,
        IStatsService service,
        CancellationToken ct)
    {
        var result = await service.GetAsync(code, ct);
        return result.ToHttpResult();
    }
}
