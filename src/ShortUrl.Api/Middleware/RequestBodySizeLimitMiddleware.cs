using Microsoft.AspNetCore.Http.Features;

namespace ShortUrl.Api.Middleware;

/// <summary>
/// Caps request body size at the configured byte limit (P3-Sec-05).
///
/// Two layers of defence:
/// 1. Reject early via Content-Length header (cheap; covers well-behaved clients).
/// 2. Lower <see cref="IHttpMaxRequestBodySizeFeature.MaxRequestBodySize"/> so chunked /
///    streaming reads also fail the moment they exceed the cap.
///
/// Why a middleware instead of <c>Kestrel.Limits.MaxRequestBodySize</c> alone:
/// the in-memory TestServer used by integration tests does not enforce Kestrel's
/// limit; a middleware works in both TestServer and Kestrel, keeping prod and
/// test behaviour aligned.
/// </summary>
public sealed class RequestBodySizeLimitMiddleware
{
    private readonly RequestDelegate _next;
    private readonly long _maxBytes;

    public RequestBodySizeLimitMiddleware(RequestDelegate next, long maxBytes)
    {
        _next = next;
        _maxBytes = maxBytes;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.ContentLength is { } length && length > _maxBytes)
        {
            context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            return;
        }

        // For chunked / unknown-length requests: lower the per-request feature so
        // Kestrel/TestServer fails the read once bytes exceed the cap.
        var feature = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (feature is not null && !feature.IsReadOnly)
        {
            feature.MaxRequestBodySize = _maxBytes;
        }

        await _next(context).ConfigureAwait(false);
    }
}
