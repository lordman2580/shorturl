using System.Threading.Channels;
using Microsoft.Extensions.Options;
using ShortUrl.Application.Abstractions.Messaging;
using ShortUrl.Domain.Entities;
using ShortUrl.Infrastructure.Options;

namespace ShortUrl.Infrastructure.BackgroundJobs;

/// <summary>
/// Bounded channel buffer; on overflow, drops the oldest event and increments
/// <see cref="DroppedCount"/> (P2 will expose as a metric).
/// </summary>
public sealed class ChannelClickEventQueue : IClickEventQueue
{
    private readonly Channel<ClickEvent> _channel;
#pragma warning disable CS0649 // assigned via Interlocked in P1
    private int _dropped;
#pragma warning restore CS0649

    public ChannelClickEventQueue(IOptions<ClickFlushOptions> opts)
    {
        _channel = Channel.CreateBounded<ClickEvent>(new BoundedChannelOptions(opts.Value.QueueCapacity)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });
    }

    public int DroppedCount => Volatile.Read(ref _dropped);

    public bool TryEnqueue(ClickEvent evt)
        => throw new NotImplementedException("P1");

    public IAsyncEnumerable<ClickEvent> ReadAllAsync(CancellationToken ct)
        => throw new NotImplementedException("P1");
}
