namespace SimpleSearchOrchestrator.Application.Abstractions;

public interface IBackgroundTaskQueue
{
    ValueTask EnqueueAsync(Guid jobId, CancellationToken cancellationToken);

    ValueTask<Guid> DequeueAsync(CancellationToken cancellationToken);
}
