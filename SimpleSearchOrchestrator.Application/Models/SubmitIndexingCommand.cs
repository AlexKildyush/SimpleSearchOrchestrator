namespace SimpleSearchOrchestrator.Application.Models;

public sealed record SubmitIndexingCommand(
    Guid? SourceId,
    string SourceName,
    string SourceLocation,
    IReadOnlyCollection<string>? Files,
    bool ForceReindex);
