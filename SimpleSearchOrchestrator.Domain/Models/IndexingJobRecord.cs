namespace SimpleSearchOrchestrator.Domain.Models;

public sealed class IndexingJobRecord
{
    public IndexingJobRecord(
        Guid id,
        Guid sourceId,
        IReadOnlyCollection<string> files,
        bool forceReindex,
        string correlationId,
        string? idempotencyKey,
        int maxAttempts,
        DateTimeOffset createdAt)
    {
        Id = id;
        SourceId = sourceId;
        Files = files;
        ForceReindex = forceReindex;
        CorrelationId = correlationId;
        IdempotencyKey = idempotencyKey;
        MaxAttempts = maxAttempts;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
        Status = IndexingJobStatus.Pending;
    }

    public Guid Id { get; }

    public Guid SourceId { get; }

    public IReadOnlyCollection<string> Files { get; }

    public bool ForceReindex { get; }

    public string CorrelationId { get; }

    public string? IdempotencyKey { get; }

    public int MaxAttempts { get; }

    public int Attempt { get; set; }

    public IndexingJobStatus Status { get; set; }

    public string? LastError { get; set; }

    public string? ExternalJobId { get; set; }

    public bool CancelRequested { get; set; }

    public DateTimeOffset CreatedAt { get; }

    public DateTimeOffset UpdatedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public IndexingJobRecord Clone()
    {
        return new IndexingJobRecord(Id, SourceId, Files.ToArray(), ForceReindex, CorrelationId, IdempotencyKey, MaxAttempts, CreatedAt)
        {
            Attempt = Attempt,
            Status = Status,
            LastError = LastError,
            ExternalJobId = ExternalJobId,
            CancelRequested = CancelRequested,
            UpdatedAt = UpdatedAt,
            CompletedAt = CompletedAt
        };
    }
}
