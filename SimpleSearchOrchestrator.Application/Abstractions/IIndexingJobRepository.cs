using SimpleSearchOrchestrator.Domain.Models;

namespace SimpleSearchOrchestrator.Application.Abstractions;

public interface IIndexingJobRepository
{
    Task AddAsync(IndexingJobRecord job, CancellationToken cancellationToken);

    Task<IndexingJobRecord?> GetAsync(Guid jobId, CancellationToken cancellationToken);

    Task<bool> UpdateAsync(Guid jobId, Func<IndexingJobRecord, bool> mutate, CancellationToken cancellationToken);
}
