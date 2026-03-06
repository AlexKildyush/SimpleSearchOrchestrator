using Microsoft.Extensions.DependencyInjection;
using SimpleSearchOrchestrator.Application.Abstractions;
using SimpleSearchOrchestrator.SearchEngineClient.Clients;

namespace SimpleSearchOrchestrator.SearchEngineClient;

public static class DependencyInjection
{
    public static IServiceCollection AddSearchEngineClient(this IServiceCollection services)
    {
        services.AddSingleton<ISearchEngineClient, MockSearchEngineClient>();
        return services;
    }
}
