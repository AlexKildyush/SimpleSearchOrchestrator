using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using SimpleSearchOrchestrator.Application.Abstractions;
using SimpleSearchOrchestrator.Application.Models;

namespace SimpleSearchOrchestrator.SearchEngineClient.Clients;

public sealed class MockSearchEngineClient : ISearchEngineClient
{
    private readonly ConcurrentDictionary<Guid, List<SearchEngineSearchHit>> _indexed = new();

    private readonly ILogger<MockSearchEngineClient> _logger;

    public MockSearchEngineClient(ILogger<MockSearchEngineClient> logger)
    {
        _logger = logger;
    }

    public async Task<SearchEngineIndexResponse> StartIndexingAsync(SearchEngineIndexRequest request, CancellationToken cancellationToken)
    {
        await Task.Delay(150, cancellationToken);

        var marker = (request.SourceLocation + " " + string.Join(',', request.Files)).ToLowerInvariant();
        var externalJobId = $"ext-{Guid.NewGuid():N}";

        if (marker.Contains("timeout"))
        {
            throw new TimeoutException("Search engine indexing timeout.");
        }

        if (marker.Contains("error"))
        {
            return new SearchEngineIndexResponse(SearchEngineIndexOutcome.Failure, externalJobId, "Search engine rejected input source.");
        }

        var docs = BuildDocuments(request);
        if (marker.Contains("partial"))
        {
            var partial = docs.Take(Math.Max(1, docs.Count / 2)).ToList();
            _indexed[request.SourceId] = partial;
            _logger.LogWarning("Mock engine partial indexing for source {SourceId}", request.SourceId);
            return new SearchEngineIndexResponse(SearchEngineIndexOutcome.Partial, externalJobId, "Part of files failed to index.");
        }

        _indexed[request.SourceId] = docs;
        _logger.LogInformation("Mock engine indexed source {SourceId} with {Count} files", request.SourceId, docs.Count);
        return new SearchEngineIndexResponse(SearchEngineIndexOutcome.Success, externalJobId, null);
    }

    public Task<bool> CancelIndexingAsync(string externalJobId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _logger.LogInformation("Mock engine canceled external job {ExternalJobId}", externalJobId);
        return Task.FromResult(true);
    }

    public Task<SearchEngineSearchResponse> SearchAsync(string query, int limit, string correlationId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var normalizedQuery = query.Trim();

        if (normalizedQuery.Contains("engine-timeout", StringComparison.OrdinalIgnoreCase))
        {
            throw new TimeoutException("Search engine search timeout.");
        }

        if (normalizedQuery.Contains("engine-error", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Search engine search failed.");
        }

        var hits = _indexed.Values
            .SelectMany(x => x)
            .Where(hit => hit.Snippet.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase) || hit.FilePath.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase))
            .Take(Math.Clamp(limit, 1, 100))
            .ToArray();

        return Task.FromResult(new SearchEngineSearchResponse(hits));
    }

    private static List<SearchEngineSearchHit> BuildDocuments(SearchEngineIndexRequest request)
    {
        var files = request.Files.Any()
            ? request.Files
            : new[] { "README.md", "docs/overview.md", "src/main.txt" };

        return files
            .Select(file => new SearchEngineSearchHit(
                request.SourceName,
                file,
                $"Indexed content of '{file}' from source '{request.SourceName}' at '{request.SourceLocation}'"))
            .ToList();
    }
}
