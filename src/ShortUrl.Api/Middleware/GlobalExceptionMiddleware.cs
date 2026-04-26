using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ShortUrl.Api.Middleware;

/// <summary>
/// Catches unhandled exceptions and converts them to RFC 7807 ProblemDetails.
/// Always includes the active <see cref="Activity"/> trace id (or HttpContext
/// fallback) so an operator can pivot from a 500 alert to the matching span
/// in Seq.
/// </summary>
public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (NotImplementedException ex)
        {
            _logger.LogWarning(ex, "P0 stub hit: {Path}", context.Request.Path);
            await WriteProblemAsync(context, StatusCodes.Status501NotImplemented,
                "Not Implemented",
                "https://tools.ietf.org/html/rfc7231#section-6.6.2",
                "This endpoint is part of the P0 skeleton; implementation lands in P1.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception at {Path}", context.Request.Path);
            await WriteProblemAsync(context, StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                "https://tools.ietf.org/html/rfc7231#section-6.6.1",
                _env.IsDevelopment() ? ex.Message : null);
        }
    }

    private static async Task WriteProblemAsync(
        HttpContext context, int statusCode, string title, string typeUri, string? detail)
    {
        if (context.Response.HasStarted) return;

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";

        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;

        var problem = new ProblemDetails
        {
            Type = typeUri,
            Title = title,
            Status = statusCode,
            Detail = detail,
            Instance = context.Request.Path
        };
        problem.Extensions["traceId"] = traceId;

        await context.Response.WriteAsJsonAsync(problem);
    }
}
