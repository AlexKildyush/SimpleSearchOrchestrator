namespace SimpleSearchOrchestrator.Application.Models;

public sealed record SearchEngineSearchResponse(IReadOnlyCollection<SearchEngineSearchHit> Hits);
