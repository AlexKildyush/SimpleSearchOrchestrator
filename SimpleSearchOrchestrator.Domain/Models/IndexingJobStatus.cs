namespace SimpleSearchOrchestrator.Domain.Models;

public enum IndexingJobStatus
{
    Pending = 0,
    InProgress = 1,
    Completed = 2,
    PartiallyCompleted = 3,
    Failed = 4,
    TimedOut = 5,
    Canceled = 6
}
