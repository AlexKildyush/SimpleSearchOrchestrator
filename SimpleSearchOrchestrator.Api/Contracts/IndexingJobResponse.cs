using SimpleSearchOrchestrator.Domain.Models;

namespace SimpleSearchOrchestrator.Api.Contracts;

public sealed record IndexingJobResponse(
    Guid JobId,
    Guid SourceId,
    string Status,
    int Attempt,
    int MaxAttempts,
    string? LastError,
    string? ExternalJobId,
    bool CancelRequested,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? CompletedAt)
{
    public static IndexingJobResponse From(IndexingJobRecord job)
    {
        return new IndexingJobResponse(
            job.Id,
            job.SourceId,
            job.Status.ToString(),
            job.Attempt,
            job.MaxAttempts,
            job.LastError,
            job.ExternalJobId,
            job.CancelRequested,
            job.CreatedAt,
            job.UpdatedAt,
            job.CompletedAt);
    }
}
