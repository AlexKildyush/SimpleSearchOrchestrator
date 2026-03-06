namespace SimpleSearchOrchestrator.Application.Configuration;

public sealed class OrchestratorOptions
{
    public const string SectionName = "Orchestrator";

    public int MaxAttempts { get; set; } = 3;

    public int RetryBackoffMs { get; set; } = 200;
}
