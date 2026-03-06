using SimpleSearchOrchestrator.Application.Models;
using SimpleSearchOrchestrator.Domain.Models;

namespace SimpleSearchOrchestrator.Application.Abstractions;

public interface IIndexingOrchestrator
{
    Task<SubmitIndexingResult> SubmitIndexingAsync(SubmitIndexingCommand command, string? idempotencyKey, string correlationId, CancellationToken cancellationToken);

    Task<IndexingJobRecord?> GetJobAsync(Guid jobId, CancellationToken cancellationToken);

    Task<SourceRecord?> GetSourceAsync(Guid sourceId, CancellationToken cancellationToken);

    Task<CancelJobResult> CancelJobAsync(Guid jobId, string correlationId, CancellationToken cancellationToken);

    Task<SearchResult> SearchAsync(string query, int limit, string correlationId, CancellationToken cancellationToken);

    Task ProcessJobAsync(Guid jobId, CancellationToken cancellationToken);
}
