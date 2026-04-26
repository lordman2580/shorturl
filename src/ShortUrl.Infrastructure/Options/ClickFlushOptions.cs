using System.ComponentModel.DataAnnotations;

namespace ShortUrl.Infrastructure.Options;

public sealed class ClickFlushOptions
{
    public const string Section = "ClickFlush";

    [Range(1, 10_000)]
    public int BatchSize { get; init; } = 100;

    public TimeSpan FlushInterval { get; init; } = TimeSpan.FromSeconds(5);

    [Range(1, 1_000_000)]
    public int QueueCapacity { get; init; } = 10_000;
}
