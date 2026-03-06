using SimpleSearchOrchestrator.Domain.Models;

namespace SimpleSearchOrchestrator.Application.Abstractions;

public interface ISourceRepository
{
    Task<SourceRecord?> GetAsync(Guid sourceId, CancellationToken cancellationToken);

    Task<SourceRecord> UpsertAsync(SourceRecord source, CancellationToken cancellationToken);

    Task<bool> UpdateAsync(Guid sourceId, Func<SourceRecord, bool> mutate, CancellationToken cancellationToken);
}
