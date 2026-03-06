namespace SimpleSearchOrchestrator.Application.Models;

public sealed record SearchEngineIndexRequest(
    Guid SourceId,
    string SourceName,
    string SourceLocation,
    IReadOnlyCollection<string> Files,
    bool ForceReindex,
    string CorrelationId);
