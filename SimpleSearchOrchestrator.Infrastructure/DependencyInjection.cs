using Microsoft.Extensions.DependencyInjection;
using SimpleSearchOrchestrator.Application.Abstractions;
using SimpleSearchOrchestrator.Infrastructure.Queue;
using SimpleSearchOrchestrator.Infrastructure.Repositories;
using SimpleSearchOrchestrator.Infrastructure.Workers;

namespace SimpleSearchOrchestrator.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<ISourceRepository, InMemorySourceRepository>();
        services.AddSingleton<IIndexingJobRepository, InMemoryIndexingJobRepository>();
        services.AddSingleton<IIdempotencyStore, InMemoryIdempotencyStore>();
        services.AddSingleton<IBackgroundTaskQueue, BackgroundTaskQueue>();
        services.AddHostedService<IndexingWorker>();
        return services;
    }
}
