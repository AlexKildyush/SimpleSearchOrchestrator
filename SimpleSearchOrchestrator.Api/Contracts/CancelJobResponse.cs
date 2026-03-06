namespace SimpleSearchOrchestrator.Api.Contracts;

public sealed record CancelJobResponse(Guid JobId, string Status);
