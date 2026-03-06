using SimpleSearchOrchestrator.Application.Abstractions;
using SimpleSearchOrchestrator.Application.Models;

namespace SimpleSearchOrchestrator.Tests.TestDoubles;

public sealed class SequenceSearchEngineClient : ISearchEngineClient
{
    private readonly SearchEngineIndexOutcome _outcome;

    public SequenceSearchEngineClient(SearchEngineIndexOutcome outcome)
    {
        _outcome = outcome;
    }

    public Task<SearchEngineIndexResponse> StartIndexingAsync(SearchEngineIndexRequest request, CancellationToken cancellationToken)
    {
        var response = _outcome switch
        {
            SearchEngineIndexOutcome.Partial => new SearchEngineIndexResponse(_outcome, "ext-1", "partial"),
            SearchEngineIndexOutcome.Failure => new SearchEngineIndexResponse(_outcome, "ext-1", "failed"),
            _ => new SearchEngineIndexResponse(_outcome, "ext-1", null)
        };

        return Task.FromResult(response);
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
