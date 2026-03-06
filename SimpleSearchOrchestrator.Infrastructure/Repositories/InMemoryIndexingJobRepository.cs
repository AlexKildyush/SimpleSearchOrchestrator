using System.Collections.Concurrent;
using SimpleSearchOrchestrator.Application.Abstractions;
using SimpleSearchOrchestrator.Domain.Models;

namespace SimpleSearchOrchestrator.Infrastructure.Repositories;

public sealed class InMemoryIndexingJobRepository : IIndexingJobRepository
{
    private readonly ConcurrentDictionary<Guid, IndexingJobRecord> _jobs = new();

    private readonly object _gate = new();

    public Task AddAsync(IndexingJobRecord job, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_jobs.TryAdd(job.Id, job.Clone()))
        {
            throw new InvalidOperationException($"Job '{job.Id}' already exists.");
        }

        return Task.CompletedTask;
    }

    public Task<IndexingJobRecord?> GetAsync(Guid jobId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_jobs.TryGetValue(jobId, out var job) ? job.Clone() : null);
    }

    public Task<bool> UpdateAsync(Guid jobId, Func<IndexingJobRecord, bool> mutate, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            if (!_jobs.TryGetValue(jobId, out var job))
            {
                return Task.FromResult(false);
            }

            return Task.FromResult(mutate(job));
        }
    }
}
