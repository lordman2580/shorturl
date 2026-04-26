using System.ComponentModel.DataAnnotations;

namespace ShortUrl.Infrastructure.Options;

/// <summary>
/// OpenTelemetry + Seq sink configuration.
/// All values can be left blank to disable the OTLP exporter (logs/traces stay
/// in-process via Serilog console only).
/// </summary>
public sealed class ObservabilityOptions
{
    public const string Section = "Observability";

    [Required] public string ServiceName { get; init; } = "shorturl-api";

    /// <summary>
    /// Set to false in tests / environments without Seq running. When false the
    /// OTLP exporter is not registered; tracing instrumentation still emits
    /// activities for in-process consumers.
    /// </summary>
    public bool Enabled { get; init; } = true;

    /// <summary>OTLP HTTP base URL (Seq default: http://localhost:5341).</summary>
    public string OtlpEndpoint { get; init; } = "http://localhost:5341";

    /// <summary>API key header sent with each export. Empty for local Seq.</summary>
    public string? ApiKey { get; init; }
}
