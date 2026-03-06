namespace SimpleSearchOrchestrator.Application.Models;

public sealed record IdempotencyRecord(string Key, string RequestHash, Guid JobId, DateTimeOffset CreatedAt);
