using SimpleSearchOrchestrator.Application.Abstractions;
using SimpleSearchOrchestrator.Application.Models;

namespace SimpleSearchOrchestrator.Tests.TestDoubles;

public sealed class TimeoutSearchEngineClient : ISearchEngineClient
{
    public Task<SearchEngineIndexResponse> StartIndexingAsync(SearchEngineIndexRequest request, CancellationToken cancellationToken)
    {
        throw new TimeoutException("timeout");
    }

    public Task<bool> CancelIndexingAsync(string externalJobId, CancellationToken cancellationToken)
    {
        return Task.FromResult(true);
    }

    public Task<SearchEngineSearchResponse> SearchAsync(string query, int limit, string correlationId, CancellationToken cancellationToken)
    {
        return Task.FromResult(new SearchEngineSearchResponse(Array.Empty<SearchEngineSearchHit>()));
    }
}
