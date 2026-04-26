using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ShortUrl.Application.Abstractions.Messaging;

namespace ShortUrl.Infrastructure.BackgroundJobs;

public sealed class ClickEventFlushService : BackgroundService
{
    private readonly IClickEventQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ClickEventFlushService> _logger;

    public ClickEventFlushService(
        IClickEventQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<ClickEventFlushService> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
        => throw new NotImplementedException("P1");
}
