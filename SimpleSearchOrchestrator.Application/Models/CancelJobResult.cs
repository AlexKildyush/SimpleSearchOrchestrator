namespace SimpleSearchOrchestrator.Application.Models;

public sealed record CancelJobResult(Guid JobId, CancelJobStatus Status);
