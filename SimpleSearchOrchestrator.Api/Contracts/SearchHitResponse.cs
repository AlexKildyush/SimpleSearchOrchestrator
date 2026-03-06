namespace SimpleSearchOrchestrator.Api.Contracts;

public sealed record SearchHitResponse(string SourceName, string FilePath, string Snippet);
