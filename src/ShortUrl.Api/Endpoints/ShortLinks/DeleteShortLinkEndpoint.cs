using ShortUrl.Application.ShortLinks.Delete;

namespace ShortUrl.Api.Endpoints.ShortLinks;

public sealed class DeleteShortLinkEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/links/{code}", Handle)
           .WithName("DeleteShortLink")
           .RequireAuthorization("Authenticated");
    }

    private static async Task<IResult> Handle(
        string code,
        IDeleteShortLinkService service,
        CancellationToken ct)
    {
        var result = await service.DeleteAsync(code, ct);
        return result.ToHttpResult();
    }
}
