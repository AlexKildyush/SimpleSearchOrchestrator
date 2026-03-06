using SimpleSearchOrchestrator.Application.Abstractions;

namespace SimpleSearchOrchestrator.Tests.TestDoubles;

public sealed class TestClock : IClock
{
    private DateTimeOffset _now = new(2026, 3, 6, 12, 0, 0, TimeSpan.Zero);

    public DateTimeOffset UtcNow => _now = _now.AddSeconds(1);
}
