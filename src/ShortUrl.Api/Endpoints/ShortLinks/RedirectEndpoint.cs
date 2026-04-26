using ShortUrl.Application.ShortLinks.Redirect;

namespace ShortUrl.Api.Endpoints.ShortLinks;

public sealed class RedirectEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/{code}", Handle)
           .WithName("Redirect")
           .AllowAnonymous();
    }

    private static async Task<IResult> Handle(
        string code,
        IRedirectService service,
        HttpContext http,
        CancellationToken ct)
    {
        var ip = http.Connection.RemoteIpAddress?.ToString();
        var ua = http.Request.Headers.UserAgent.ToString();
        var result = await service.ResolveAsync(code, ip, ua, ct);
        return result.IsSuccess
            ? Results.Redirect(result.Value!.OriginalUrl, permanent: false, preserveMethod: false)
            : result.ToHttpResult();
    }
}
