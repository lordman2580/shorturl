using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using ShortUrl.Infrastructure.Options;

namespace ShortUrl.Api.DependencyInjection;

/// <summary>
/// Wires OpenTelemetry tracing for ASP.NET Core, HttpClient, and Npgsql.
/// OTLP exporter targets Seq (or any OTLP/HTTP endpoint). When
/// <see cref="ObservabilityOptions.Enabled"/> is false the exporter is not
/// registered — instrumentation still produces activities for in-process
/// consumers (tests, debuggers).
///
/// Serilog OTLP sink is configured separately at the host-builder stage in
/// <c>Program.cs</c>.
///
/// Redis client tracing is intentionally omitted for now — the
/// `OpenTelemetry.Instrumentation.StackExchangeRedis` package is in pre-release
/// and its DI wiring is unstable. Future P3 follow-up.
/// </summary>
public static class ObservabilityServiceCollectionExtensions
{
    public static IServiceCollection AddObservability(this IServiceCollection services, IConfiguration config)
    {
        ArgumentNullException.ThrowIfNull(config);

        services.AddOptions<ObservabilityOptions>()
            .Bind(config.GetSection(ObservabilityOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        var opts = config.GetSection(ObservabilityOptions.Section).Get<ObservabilityOptions>()
                   ?? new ObservabilityOptions();

        services.AddOpenTelemetry()
            .ConfigureResource(r => r.AddService(opts.ServiceName))
            .WithTracing(t =>
            {
                t.AddAspNetCoreInstrumentation()
                 .AddHttpClientInstrumentation()
                 // Npgsql 8+ emits to its own ActivitySource. The Npgsql.OpenTelemetry
                 // package just makes the source name discoverable.
                 .AddSource("Npgsql");

                if (opts.Enabled)
                {
                    t.AddOtlpExporter(o =>
                    {
                        o.Endpoint = new Uri(opts.OtlpEndpoint.TrimEnd('/') + "/ingest/otlp/v1/traces");
                        o.Protocol = OpenTelemetry.Exporter.OtlpExportProtocol.HttpProtobuf;
                        if (!string.IsNullOrEmpty(opts.ApiKey))
                        {
                            o.Headers = $"X-Seq-ApiKey={opts.ApiKey}";
                        }
                    });
                }
            });

        return services;
    }
}
