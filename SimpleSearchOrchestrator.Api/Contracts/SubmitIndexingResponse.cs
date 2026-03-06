using SimpleSearchOrchestrator.Application.Models;

namespace SimpleSearchOrchestrator.Api.Contracts;

public sealed record SubmitIndexingResponse(
    Guid JobId,
    Guid SourceId,
    string Status,
    bool IsIdempotentReplay,
    DateTimeOffset CreatedAt)
{
    public static SubmitIndexingResponse From(SubmitIndexingResult result)
    {
        return new SubmitIndexingResponse(
            result.Job.Id,
            result.Job.SourceId,
            result.Job.Status.ToString(),
            result.IsIdempotentReplay,
            result.Job.CreatedAt);
    }
}
