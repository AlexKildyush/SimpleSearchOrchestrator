using SimpleSearchOrchestrator.Application.Abstractions;

namespace SimpleSearchOrchestrator.Application.Services;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
