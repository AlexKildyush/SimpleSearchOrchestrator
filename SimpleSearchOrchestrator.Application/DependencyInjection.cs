using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SimpleSearchOrchestrator.Application.Abstractions;
using SimpleSearchOrchestrator.Application.Services;

namespace SimpleSearchOrchestrator.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton<IClock, SystemClock>();
        services.TryAddSingleton<IIndexingOrchestrator, IndexingOrchestrator>();
        return services;
    }
}
