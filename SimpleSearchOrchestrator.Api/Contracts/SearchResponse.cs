using SimpleSearchOrchestrator.Application.Models;

namespace SimpleSearchOrchestrator.Api.Contracts;

public sealed record SearchResponse(string Query, IReadOnlyCollection<SearchHitResponse> Hits, DateTimeOffset RequestedAt)
{
    public static SearchResponse From(SearchResult result)
    {
        return new SearchResponse(
            result.Query,
            result.Hits.Select(static hit => new SearchHitResponse(hit.SourceName, hit.FilePath, hit.Snippet)).ToArray(),
            result.RequestedAt);
    }
}
