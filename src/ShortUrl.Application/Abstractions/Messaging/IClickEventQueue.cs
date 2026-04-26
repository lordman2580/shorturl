using ShortUrl.Domain.Entities;

namespace ShortUrl.Application.Abstractions.Messaging;

/// <summary>
/// In-process bounded buffer for click events. Producer-consumer pattern;
/// hot redirect path enqueues without blocking, BackgroundService drains in batches.
/// </summary>
public interface IClickEventQueue
{
    bool TryEnqueue(ClickEvent evt);
    IAsyncEnumerable<ClickEvent> ReadAllAsync(CancellationToken ct);
    int DroppedCount { get; }
}
