namespace SimpleSearchOrchestrator.Application.Models;

public sealed record SearchResult(string Query, IReadOnlyCollection<SearchHit> Hits, DateTimeOffset RequestedAt);
