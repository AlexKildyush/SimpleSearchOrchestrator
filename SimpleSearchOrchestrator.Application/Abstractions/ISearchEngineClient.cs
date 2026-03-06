using SimpleSearchOrchestrator.Application.Models;

namespace SimpleSearchOrchestrator.Application.Abstractions;

public interface ISearchEngineClient
{
    Task<SearchEngineIndexResponse> StartIndexingAsync(SearchEngineIndexRequest request, CancellationToken cancellationToken);

    Task<bool> CancelIndexingAsync(string externalJobId, CancellationToken cancellationToken);

    Task<SearchEngineSearchResponse> SearchAsync(string query, int limit, string correlationId, CancellationToken cancellationToken);
}
