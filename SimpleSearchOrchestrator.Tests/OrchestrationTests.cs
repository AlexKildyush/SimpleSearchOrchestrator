using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SimpleSearchOrchestrator.Application.Abstractions;
using SimpleSearchOrchestrator.Application.Configuration;
using SimpleSearchOrchestrator.Application.Models;
using SimpleSearchOrchestrator.Application.Services;
using SimpleSearchOrchestrator.Domain.Models;
using SimpleSearchOrchestrator.Infrastructure.Queue;
using SimpleSearchOrchestrator.Infrastructure.Repositories;
using SimpleSearchOrchestrator.Tests.TestDoubles;

namespace SimpleSearchOrchestrator.Tests;

public sealed class OrchestrationTests
{
    [Fact]
    public async Task Submit_WithSameIdempotencyKey_ReturnsExistingJob()
    {
        var orchestrator = CreateOrchestrator(new SequenceSearchEngineClient(SearchEngineIndexOutcome.Success));
        var command = new SubmitIndexingCommand(null, "src", "path", new[] { "a.txt" }, false);

        var first = await orchestrator.SubmitIndexingAsync(command, "key-1", "corr-1", CancellationToken.None);
        var second = await orchestrator.SubmitIndexingAsync(command, "key-1", "corr-1", CancellationToken.None);

        Assert.Equal(first.Job.Id, second.Job.Id);
        Assert.True(second.IsIdempotentReplay);
    }

    [Fact]
    public async Task ProcessJob_WhenPartial_SetsPartiallyCompletedStatus()
    {
        var sourceRepo = new InMemorySourceRepository();
        var orchestrator = CreateOrchestrator(new SequenceSearchEngineClient(SearchEngineIndexOutcome.Partial), sourceRepo);
        var command = new SubmitIndexingCommand(null, "src", "path", new[] { "f1.txt", "f2.txt" }, false);
        var submit = await orchestrator.SubmitIndexingAsync(command, null, "corr-2", CancellationToken.None);

        await orchestrator.ProcessJobAsync(submit.Job.Id, CancellationToken.None);

        var job = await orchestrator.GetJobAsync(submit.Job.Id, CancellationToken.None);
        var source = await sourceRepo.GetAsync(submit.Job.SourceId, CancellationToken.None);

        Assert.NotNull(job);
        Assert.Equal(IndexingJobStatus.PartiallyCompleted, job!.Status);
        Assert.NotNull(source);
        Assert.Equal(IndexingJobStatus.PartiallyCompleted, source!.LastJobStatus);
    }

    [Fact]
    public async Task ProcessJob_WhenTimeout_RetriesAndEndsTimedOut()
    {
        var orchestrator = CreateOrchestrator(new TimeoutSearchEngineClient(), maxAttempts: 2);
        var command = new SubmitIndexingCommand(null, "src", "timeout", Array.Empty<string>(), false);
        var submit = await orchestrator.SubmitIndexingAsync(command, null, "corr-3", CancellationToken.None);

        await orchestrator.ProcessJobAsync(submit.Job.Id, CancellationToken.None);
        await orchestrator.ProcessJobAsync(submit.Job.Id, CancellationToken.None);

        var job = await orchestrator.GetJobAsync(submit.Job.Id, CancellationToken.None);

        Assert.NotNull(job);
        Assert.Equal(2, job!.Attempt);
        Assert.Equal(IndexingJobStatus.TimedOut, job.Status);
    }

    [Fact]
    public async Task CancelJob_WhenPending_MarksCanceled()
    {
        var orchestrator = CreateOrchestrator(new SequenceSearchEngineClient(SearchEngineIndexOutcome.Success));
        var submit = await orchestrator.SubmitIndexingAsync(new SubmitIndexingCommand(null, "src", "path", null, false), null, "corr-4", CancellationToken.None);

        var result = await orchestrator.CancelJobAsync(submit.Job.Id, "corr-4", CancellationToken.None);
        var job = await orchestrator.GetJobAsync(submit.Job.Id, CancellationToken.None);

        Assert.Equal(CancelJobStatus.Canceled, result.Status);
        Assert.NotNull(job);
        Assert.Equal(IndexingJobStatus.Canceled, job!.Status);
    }

    private static IIndexingOrchestrator CreateOrchestrator(ISearchEngineClient searchEngineClient, ISourceRepository? sourceRepo = null, int maxAttempts = 3)
    {
        sourceRepo ??= new InMemorySourceRepository();
        var jobRepo = new InMemoryIndexingJobRepository();
        var idempotency = new InMemoryIdempotencyStore();
        var queue = new BackgroundTaskQueue();
        var options = Options.Create(new OrchestratorOptions { MaxAttempts = maxAttempts, RetryBackoffMs = 0 });

        return new IndexingOrchestrator(
            sourceRepo,
            jobRepo,
            idempotency,
            queue,
            searchEngineClient,
            new TestClock(),
            options,
            NullLogger<IndexingOrchestrator>.Instance);
    }
}
