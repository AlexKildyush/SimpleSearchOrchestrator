namespace SimpleSearchOrchestrator.Api.Contracts;

public sealed record SubmitIndexingRequest(
    Guid? SourceId,
    string SourceName,
    string SourceLocation,
    IReadOnlyCollection<string>? Files,
    bool ForceReindex = false);
