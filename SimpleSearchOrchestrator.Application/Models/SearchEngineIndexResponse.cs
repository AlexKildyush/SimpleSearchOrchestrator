namespace SimpleSearchOrchestrator.Application.Models;

public sealed record SearchEngineIndexResponse(SearchEngineIndexOutcome Outcome, string ExternalJobId, string? ErrorMessage);
