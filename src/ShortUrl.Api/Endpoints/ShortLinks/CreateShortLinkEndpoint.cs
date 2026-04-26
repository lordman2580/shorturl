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
        CancellationToken ct)
    {
        var result = await service.CreateAsync(command, ct);
        return result.ToCreatedResult("/{0}", v => v.Code);
    }
}
