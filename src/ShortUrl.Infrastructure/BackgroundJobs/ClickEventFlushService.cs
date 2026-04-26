using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShortUrl.Application.Abstractions.Messaging;
using ShortUrl.Application.Abstractions.Persistence;
using ShortUrl.Domain.Entities;
using ShortUrl.Infrastructure.Options;

namespace ShortUrl.Infrastructure.BackgroundJobs;

/// <summary>
/// Drains <see cref="IClickEventQueue"/> in batches of
/// <see cref="ClickFlushOptions.BatchSize"/> (or every
/// <see cref="ClickFlushOptions.FlushInterval"/>, whichever comes first) and
/// hands the batch to <see cref="IClickEventRepository.BulkInsertAsync"/>.
///
/// Repository scope is created per flush — never spans flushes — so a long
/// quiet period doesn't keep a Npgsql connection idle-pinned in the queue.
/// </summary>
public sealed class ClickEventFlushService : BackgroundService
{
    private readonly IClickEventQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ClickEventFlushService> _logger;
    private readonly ClickFlushOptions _opts;

    public ClickEventFlushService(
        IClickEventQueue queue,
        IServiceScopeFactory scopeFactory,
        IOptions<ClickFlushOptions> opts,
        ILogger<ClickEventFlushService> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
        _opts = opts.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var buffer = new List<ClickEvent>(_opts.BatchSize);
        var flushDeadline = DateTimeOffset.UtcNow.Add(_opts.FlushInterval);

        try
        {
            await foreach (var evt in _queue.ReadAllAsync(stoppingToken).ConfigureAwait(false))
            {
                buffer.Add(evt);

                var sizeReached = buffer.Count >= _opts.BatchSize;
                var deadlineReached = DateTimeOffset.UtcNow >= flushDeadline;

                if (sizeReached || deadlineReached)
                {
                    await FlushAsync(buffer, stoppingToken).ConfigureAwait(false);
                    buffer.Clear();
                    flushDeadline = DateTimeOffset.UtcNow.Add(_opts.FlushInterval);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // shutdown
        }

        // Drain any leftovers on shutdown.
        if (buffer.Count > 0)
        {
            try
            {
                await FlushAsync(buffer, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to flush {Count} click event(s) during shutdown.", buffer.Count);
            }
        }
    }

    private async Task FlushAsync(List<ClickEvent> batch, CancellationToken ct)
    {
        if (batch.Count == 0) return;

        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var repo = scope.ServiceProvider.GetRequiredService<IClickEventRepository>();
            await repo.BulkInsertAsync(batch, ct).ConfigureAwait(false);
            _logger.LogDebug("Flushed {Count} click event(s).", batch.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to bulk insert {Count} click event(s); batch dropped.", batch.Count);
        }
    }
}
