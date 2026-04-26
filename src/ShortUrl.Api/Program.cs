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
    .AddInfrastructure(builder.Configuration);

var app = builder.Build();

await app.Services.RunMigrationsAsync();

app.UseSerilogRequestLogging();
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseRateLimiter();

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
