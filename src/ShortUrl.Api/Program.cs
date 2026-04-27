using Scalar.AspNetCore;
using Serilog;
using Serilog.Sinks.OpenTelemetry;
using ShortUrl.Api.Configuration;
using ShortUrl.Api.DependencyInjection;
using ShortUrl.Api.Endpoints;
using ShortUrl.Api.Middleware;
using ShortUrl.Api.Startup;
using ShortUrl.Application.DependencyInjection;
using ShortUrl.Infrastructure.DependencyInjection;
using ShortUrl.Infrastructure.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddEncryptedConfiguration();

// P3.6.5: cap request body at the configured max (default 4 KB — short-URL POSTs
// are < 1 KB; we have no upload endpoint). Override via Kestrel:Limits:MaxRequestBodySize.
builder.WebHost.ConfigureKestrel((context, options) =>
{
    var maxBody = context.Configuration.GetValue<long?>("Kestrel:Limits:MaxRequestBodySize") ?? 4 * 1024L;
    options.Limits.MaxRequestBodySize = maxBody;
});

var observability = builder.Configuration
    .GetSection(ObservabilityOptions.Section)
    .Get<ObservabilityOptions>() ?? new ObservabilityOptions();

builder.Host.UseSerilog((ctx, lc) =>
{
    lc.ReadFrom.Configuration(ctx.Configuration)
      .Enrich.FromLogContext()
      .Enrich.WithMachineName()
      .Enrich.WithProcessId()
      .Enrich.WithThreadId()
      .WriteTo.Console();

    if (observability.Enabled)
    {
        lc.WriteTo.OpenTelemetry(o =>
        {
            o.Endpoint = observability.OtlpEndpoint.TrimEnd('/') + "/ingest/otlp/v1/logs";
            o.Protocol = OtlpProtocol.HttpProtobuf;
            o.ResourceAttributes = new Dictionary<string, object>
            {
                ["service.name"] = observability.ServiceName
            };
            if (!string.IsNullOrEmpty(observability.ApiKey))
            {
                o.Headers = new Dictionary<string, string>
                {
                    ["X-Seq-ApiKey"] = observability.ApiKey
                };
            }
        });
    }
});

builder.Services
    .AddApi(builder.Configuration)
    .AddObservability(builder.Configuration)
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddForwardedHeadersIfNeeded(builder.Configuration, builder.Environment);

var app = builder.Build();

await app.Services.RunMigrationsAsync();

// P3-Sec-02: surface real client IP / Host from CF Workers BEFORE any
// downstream middleware reads them (rate limiter / endpoint URL composition).
// Skipped in Development (no proxy in front of `dotnet run`).
if (!app.Environment.IsDevelopment())
{
    app.UseForwardedHeaders();
}

app.UseSerilogRequestLogging();
app.UseMiddleware<GlobalExceptionMiddleware>();

// P3-Sec-05: cap request body BEFORE rate limiter / auth so oversized payloads
// are dropped immediately. 4 KB default; override via Kestrel:Limits:MaxRequestBodySize.
{
    var maxBody = builder.Configuration.GetValue<long?>("Kestrel:Limits:MaxRequestBodySize") ?? 4 * 1024L;
    app.UseMiddleware<RequestBodySizeLimitMiddleware>(maxBody);
}

// P3-Sec-07: security headers (X-Content-Type-Options, X-Frame-Options, HSTS,
// Referrer-Policy). HSTS only emitted for HTTPS (Production-like) so localhost
// dev doesn't accidentally lock browsers into HTTPS for 1y.
// P3-Sec-08: HSTS lives here too (single source of truth, vs UseHsts).
app.UseSecurityHeaders(policies => policies
    .AddDefaultSecurityHeaders()
    .AddStrictTransportSecurityMaxAgeIncludeSubDomains(maxAgeInSeconds: 60 * 60 * 24 * 365)
    .AddFrameOptionsDeny()
    .RemoveServerHeader());

// P3-Sec-04: CORS — Public policy applied globally; OAuthCallback can be applied
// per-endpoint via .RequireCors("OAuthCallback") if registered.
app.UseCors("Public");

// P3-Sec-01: reject direct origin traffic that didn't come through CF Workers.
// Runs BEFORE the rate limiter so the limiter doesn't waste tokens on rejected
// requests; runs AFTER GlobalException so its 403 ProblemDetails still gets
// observability logging.
app.UseMiddleware<GatewaySecretMiddleware>();

app.UseRateLimiter();

// P3-Sec-08: app-layer HTTPS redirect (Production only — Bicep already sets
// allowInsecure=false at the ACA ingress, this is defence-in-depth).
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    // /openapi/v1.json — raw OpenAPI document
    // /scalar/v1 — interactive UI (replaces classic Swagger UI on .NET 9)
    app.MapOpenApi();
    app.MapScalarApiReference(opts =>
    {
        opts.WithTitle("ShortUrl API")
            .WithTheme(ScalarTheme.Mars);
    });
}

app.MapEndpoints();
app.Run();

public partial class Program;
