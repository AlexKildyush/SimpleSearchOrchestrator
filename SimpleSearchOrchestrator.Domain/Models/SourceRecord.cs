namespace SimpleSearchOrchestrator.Domain.Models;

public sealed class SourceRecord
{
    public SourceRecord(Guid id, string name, string location, DateTimeOffset createdAt)
    {
        Id = id;
        Name = name;
        Location = location;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; }

    public string Name { get; set; }

    public string Location { get; set; }

    public DateTimeOffset CreatedAt { get; }

    public DateTimeOffset UpdatedAt { get; set; }

    public DateTimeOffset? LastIndexedAt { get; set; }

    public Guid? LastJobId { get; set; }

    public IndexingJobStatus? LastJobStatus { get; set; }

    public string? LastError { get; set; }

    public SourceRecord Clone()
    {
        return new SourceRecord(Id, Name, Location, CreatedAt)
        {
            UpdatedAt = UpdatedAt,
            LastIndexedAt = LastIndexedAt,
            LastJobId = LastJobId,
            LastJobStatus = LastJobStatus,
            LastError = LastError
        };
    }
}
