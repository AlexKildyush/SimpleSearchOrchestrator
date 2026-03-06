using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SimpleSearchOrchestrator.Application.Abstractions;

namespace SimpleSearchOrchestrator.Infrastructure.Workers;

public sealed class IndexingWorker : BackgroundService
{
    private readonly IBackgroundTaskQueue _queue;

    private readonly IServiceProvider _serviceProvider;

    private readonly ILogger<IndexingWorker> _logger;

    public IndexingWorker(IBackgroundTaskQueue queue, IServiceProvider serviceProvider, ILogger<IndexingWorker> logger)
    {
        _queue = queue;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Indexing worker started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var jobId = await _queue.DequeueAsync(stoppingToken);
                using var scope = _serviceProvider.CreateScope();
                var orchestrator = scope.ServiceProvider.GetRequiredService<IIndexingOrchestrator>();
                await orchestrator.ProcessJobAsync(jobId, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected worker error");
            }
        }

        _logger.LogInformation("Indexing worker stopped");
    }
}
