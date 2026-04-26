using System.Diagnostics;
using ShortUrl.Application.Common;

namespace ShortUrl.Api.Endpoints;

/// <summary>
/// Maps domain <see cref="Result"/> / <see cref="Result{T}"/> values to ASP.NET
/// Core <see cref="IResult"/>. Failure paths emit RFC 7807 ProblemDetails with
/// stable <c>type</c> URIs and a <c>traceId</c> extension so a 4xx/5xx can be
/// pivoted to the matching span in Seq.
/// </summary>
public static class ResultExtensions
{
    public static IResult ToHttpResult<T>(this Result<T> result)
        => result.IsSuccess
            ? Results.Ok(result.Value)
            : MapError(result.Error);

    public static IResult ToCreatedResult<T>(this Result<T> result, string locationTemplate, Func<T, object> routeValues)
        => result.IsSuccess
            ? Results.Created(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                  locationTemplate, routeValues(result.Value!)), result.Value)
            : MapError(result.Error);

    public static IResult ToHttpResult(this Result result)
        => result.IsSuccess ? Results.NoContent() : MapError(result.Error);

    private static IResult MapError(Error error)
    {
        var (status, type) = StatusFor(error.Type);
        var traceId = Activity.Current?.Id;
        var extensions = traceId is null
            ? null
            : new Dictionary<string, object?> { ["traceId"] = traceId };

        return Results.Problem(
            statusCode: status,
            title: error.Code,
            detail: error.Message,
            type: type,
            extensions: extensions);
    }

    private static (int Status, string Type) StatusFor(ErrorType type) => type switch
    {
        ErrorType.Validation => (400, "https://tools.ietf.org/html/rfc7231#section-6.5.1"),
        ErrorType.Unauthorized => (401, "https://tools.ietf.org/html/rfc7235#section-3.1"),
        ErrorType.Forbidden => (403, "https://tools.ietf.org/html/rfc7231#section-6.5.3"),
        ErrorType.NotFound => (404, "https://tools.ietf.org/html/rfc7231#section-6.5.4"),
        ErrorType.Conflict => (409, "https://tools.ietf.org/html/rfc7231#section-6.5.8"),
        ErrorType.RateLimited => (429, "https://tools.ietf.org/html/rfc6585#section-4"),
        _ => (500, "https://tools.ietf.org/html/rfc7231#section-6.6.1")
    };
}
