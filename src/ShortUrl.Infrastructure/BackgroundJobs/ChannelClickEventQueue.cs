using System.Threading.Channels;
using Microsoft.Extensions.Options;
using ShortUrl.Application.Abstractions.Messaging;
using ShortUrl.Domain.Entities;
using ShortUrl.Infrastructure.Options;

namespace ShortUrl.Infrastructure.BackgroundJobs;

/// <summary>
/// Bounded in-memory click event buffer. Channel uses
/// <see cref="BoundedChannelFullMode.DropOldest"/> so the hot redirect path
/// never blocks: when the buffer is full the oldest pending event is silently
/// evicted. We approximate the eviction count by sampling
/// <see cref="ChannelReader{T}.Count"/> before each write — when count equals
/// capacity, this write is going to evict one. P2 will surface DroppedCount
/// as a metric.
/// </summary>
public sealed class ChannelClickEventQueue : IClickEventQueue
{
    private readonly Channel<ClickEvent> _channel;
    private readonly int _capacity;
    private int _dropped;

    public ChannelClickEventQueue(IOptions<ClickFlushOptions> opts)
    {
        ArgumentNullException.ThrowIfNull(opts);
        _capacity = opts.Value.QueueCapacity;
        _channel = Channel.CreateBounded<ClickEvent>(new BoundedChannelOptions(_capacity)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });
    }

    public int DroppedCount => Volatile.Read(ref _dropped);

    public bool TryEnqueue(ClickEvent evt)
    {
        ArgumentNullException.ThrowIfNull(evt);

        var willEvict = _channel.Reader.Count >= _capacity;

        if (!_channel.Writer.TryWrite(evt))
        {
            // Only happens if the channel was completed.
            return false;
        }

        if (willEvict)
        {
            Interlocked.Increment(ref _dropped);
        }
        return true;
    }

    public IAsyncEnumerable<ClickEvent> ReadAllAsync(CancellationToken ct)
        => _channel.Reader.ReadAllAsync(ct);
}
