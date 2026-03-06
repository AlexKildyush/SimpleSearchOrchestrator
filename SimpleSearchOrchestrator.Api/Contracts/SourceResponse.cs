using SimpleSearchOrchestrator.Domain.Models;

namespace SimpleSearchOrchestrator.Api.Contracts;

public sealed record SourceResponse(
    Guid SourceId,
    string Name,
    string Location,
    string? LastJobStatus,
    Guid? LastJobId,
    string? LastError,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? LastIndexedAt)
{
    public static SourceResponse From(SourceRecord source)
    {
        return new SourceResponse(
            source.Id,
            source.Name,
            source.Location,
            source.LastJobStatus?.ToString(),
            source.LastJobId,
            source.LastError,
            source.CreatedAt,
            source.UpdatedAt,
            source.LastIndexedAt);
    }
}
