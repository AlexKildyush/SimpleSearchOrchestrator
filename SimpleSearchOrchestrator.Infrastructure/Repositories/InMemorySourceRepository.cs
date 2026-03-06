using System.Collections.Concurrent;
using SimpleSearchOrchestrator.Application.Abstractions;
using SimpleSearchOrchestrator.Domain.Models;

namespace SimpleSearchOrchestrator.Infrastructure.Repositories;

public sealed class InMemorySourceRepository : ISourceRepository
{
    private readonly ConcurrentDictionary<Guid, SourceRecord> _sources = new();

    private readonly object _gate = new();

    public Task<SourceRecord?> GetAsync(Guid sourceId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_sources.TryGetValue(sourceId, out var source) ? source.Clone() : null);
    }

    public Task<SourceRecord> UpsertAsync(SourceRecord source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            if (_sources.TryGetValue(source.Id, out var existing))
            {
                existing.Name = source.Name;
                existing.Location = source.Location;
                existing.UpdatedAt = source.UpdatedAt;
                return Task.FromResult(existing.Clone());
            }

            _sources[source.Id] = source.Clone();
            return Task.FromResult(source.Clone());
        }
    }

    public Task<bool> UpdateAsync(Guid sourceId, Func<SourceRecord, bool> mutate, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            if (!_sources.TryGetValue(sourceId, out var source))
            {
                return Task.FromResult(false);
            }

            return Task.FromResult(mutate(source));
        }
    }
}
