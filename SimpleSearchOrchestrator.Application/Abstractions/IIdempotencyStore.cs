using SimpleSearchOrchestrator.Application.Models;

namespace SimpleSearchOrchestrator.Application.Abstractions;

public interface IIdempotencyStore
{
    Task<IdempotencyRecord?> GetAsync(string key, CancellationToken cancellationToken);

    Task SetAsync(IdempotencyRecord record, CancellationToken cancellationToken);
}
