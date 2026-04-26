using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ShortUrl.Api.Endpoints.Health;

/// <summary>
/// Three liveness/readiness flavors:
/// <list type="bullet">
///   <item><c>/health</c> — composite, all checks (returns ProblemDetails-style payload).</item>
///   <item><c>/health/live</c> — process is alive (no dependency probes; never 503 unless host is dying).</item>
///   <item><c>/health/ready</c> — DB + Redis reachable; what an orchestrator hits before sending traffic.</item>
/// </list>
/// </summary>
public sealed class HealthEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapHealthChecks("/health", new HealthCheckOptions
        {
            ResponseWriter = WriteHealthJsonAsync
        }).AllowAnonymous().WithName("Health");

        app.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            // No tags → only checks with no tags fire. We don't tag any with
            // "live" so this returns Healthy as long as the host is up.
            Predicate = _ => false,
            ResponseWriter = WriteHealthJsonAsync
        }).AllowAnonymous().WithName("HealthLive");

        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("ready"),
            ResponseWriter = WriteHealthJsonAsync
        }).AllowAnonymous().WithName("HealthReady");
    }

    private static async Task WriteHealthJsonAsync(HttpContext ctx, HealthReport report)
    {
        ctx.Response.ContentType = "application/json";
        var payload = new
        {
            status = report.Status.ToString(),
            totalDuration = report.TotalDuration.TotalMilliseconds,
            entries = report.Entries.ToDictionary(
                e => e.Key,
                e => new
                {
                    status = e.Value.Status.ToString(),
                    duration = e.Value.Duration.TotalMilliseconds,
                    description = e.Value.Description,
                    tags = e.Value.Tags
                })
        };
        await ctx.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}
