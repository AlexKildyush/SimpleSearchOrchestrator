using System.Collections.Concurrent;
using SimpleSearchOrchestrator.Application.Abstractions;
using SimpleSearchOrchestrator.Application.Models;

namespace SimpleSearchOrchestrator.Infrastructure.Repositories;

public sealed class InMemoryIdempotencyStore : IIdempotencyStore
{
    private readonly ConcurrentDictionary<string, IdempotencyRecord> _records = new(StringComparer.OrdinalIgnoreCase);

    public Task<IdempotencyRecord?> GetAsync(string key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_records.TryGetValue(key, out var record) ? record : null);
    }

    public Task SetAsync(IdempotencyRecord record, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _records[record.Key] = record;
        return Task.CompletedTask;
    }
}
