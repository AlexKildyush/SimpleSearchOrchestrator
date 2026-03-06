using SimpleSearchOrchestrator.Domain.Models;

namespace SimpleSearchOrchestrator.Application.Models;

public sealed record SubmitIndexingResult(IndexingJobRecord Job, bool IsIdempotentReplay);
