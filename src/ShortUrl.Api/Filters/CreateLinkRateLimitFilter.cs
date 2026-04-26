using System.Globalization;
using ShortUrl.Application.Abstractions.RateLimiting;
using ShortUrl.Application.Abstractions.Security;

namespace ShortUrl.Api.Filters;

public sealed class CreateLinkRateLimitFilter : IEndpointFilter
{
    private readonly ICurrentUserContext _ctx;
    private readonly ICreateShortLinkRateLimiter _limiter;

    public CreateLinkRateLimitFilter(ICurrentUserContext ctx, ICreateShortLinkRateLimiter limiter)
    {
        _ctx = ctx;
        _limiter = limiter;
    }

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var ip = context.HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _limiter.CheckAndConsumeAsync(_ctx.UserId, _ctx.Role, ip, context.HttpContext.RequestAborted);

        if (!result.Allowed)
        {
            if (result.RetryAfter.HasValue)
            {
                context.HttpContext.Response.Headers.RetryAfter =
                    ((int)result.RetryAfter.Value.TotalSeconds).ToString(CultureInfo.InvariantCulture);
            }
            return Results.Problem(
                statusCode: 429,
                title: "Too Many Requests",
                detail: $"Retry after {result.RetryAfter}");
        }
        return await next(context);
    }
}
