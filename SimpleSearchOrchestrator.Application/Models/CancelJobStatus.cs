namespace SimpleSearchOrchestrator.Application.Models;

public enum CancelJobStatus
{
    Canceled = 0,
    NotFound = 1,
    AlreadyFinished = 2,
    CancelRequested = 3
}
