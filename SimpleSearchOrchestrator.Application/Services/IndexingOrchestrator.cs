using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SimpleSearchOrchestrator.Application.Abstractions;
using SimpleSearchOrchestrator.Application.Configuration;
using SimpleSearchOrchestrator.Application.Exceptions;
using SimpleSearchOrchestrator.Application.Models;
using SimpleSearchOrchestrator.Domain.Models;

namespace SimpleSearchOrchestrator.Application.Services;

public sealed class IndexingOrchestrator : IIndexingOrchestrator
{
    private readonly ISourceRepository _sourceRepository;
    private readonly IIndexingJobRepository _jobRepository;
    private readonly IIdempotencyStore _idempotencyStore;
    private readonly IBackgroundTaskQueue _queue;
    private readonly ISearchEngineClient _searchEngineClient;
    private readonly IClock _clock;
    private readonly ILogger<IndexingOrchestrator> _logger;
    private readonly OrchestratorOptions _options;

    public IndexingOrchestrator(
        ISourceRepository sourceRepository,
        IIndexingJobRepository jobRepository,
        IIdempotencyStore idempotencyStore,
        IBackgroundTaskQueue queue,
        ISearchEngineClient searchEngineClient,
        IClock clock,
        IOptions<OrchestratorOptions> options,
        ILogger<IndexingOrchestrator> logger)
    {
        _sourceRepository = sourceRepository;
        _jobRepository = jobRepository;
        _idempotencyStore = idempotencyStore;
        _queue = queue;
        _searchEngineClient = searchEngineClient;
        _clock = clock;
        _logger = logger;
        _options = options.Value;
    }

    public async Task<SubmitIndexingResult> SubmitIndexingAsync(SubmitIndexingCommand command, string? idempotencyKey, string correlationId, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        var normalizedFiles = NormalizeFiles(command.Files);
        var requestHash = ComputeRequestHash(command.SourceId, command.SourceName, command.SourceLocation, normalizedFiles, command.ForceReindex);

        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            var existing = await _idempotencyStore.GetAsync(idempotencyKey, cancellationToken);
            if (existing is not null)
            {
                if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
                {
                    throw new IdempotencyConflictException("Idempotency-Key is reused with different payload.");
                }

                var existingJob = await _jobRepository.GetAsync(existing.JobId, cancellationToken);
                if (existingJob is not null)
                {
                    _logger.LogInformation("Idempotent replay for key {IdempotencyKey}, job {JobId}", idempotencyKey, existing.JobId);
                    return new SubmitIndexingResult(existingJob, IsIdempotentReplay: true);
                }
            }
        }

        var sourceId = command.SourceId ?? Guid.NewGuid();
        var source = new SourceRecord(sourceId, command.SourceName.Trim(), command.SourceLocation.Trim(), now)
        {
            UpdatedAt = now
        };

        await _sourceRepository.UpsertAsync(source, cancellationToken);

        var job = new IndexingJobRecord(
            Guid.NewGuid(),
            source.Id,
            normalizedFiles,
            command.ForceReindex,
            correlationId,
            idempotencyKey,
            _options.MaxAttempts,
            now);

        await _jobRepository.AddAsync(job, cancellationToken);
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            await _idempotencyStore.SetAsync(new IdempotencyRecord(idempotencyKey, requestHash, job.Id, now), cancellationToken);
        }

        await _queue.EnqueueAsync(job.Id, cancellationToken);

        _logger.LogInformation("Submitted indexing job {JobId} for source {SourceId}, correlation {CorrelationId}", job.Id, source.Id, correlationId);
        return new SubmitIndexingResult(job, IsIdempotentReplay: false);
    }

    public Task<IndexingJobRecord?> GetJobAsync(Guid jobId, CancellationToken cancellationToken)
    {
        return _jobRepository.GetAsync(jobId, cancellationToken);
    }

    public Task<SourceRecord?> GetSourceAsync(Guid sourceId, CancellationToken cancellationToken)
    {
        return _sourceRepository.GetAsync(sourceId, cancellationToken);
    }

    public async Task<CancelJobResult> CancelJobAsync(Guid jobId, string correlationId, CancellationToken cancellationToken)
    {
        var job = await _jobRepository.GetAsync(jobId, cancellationToken);
        if (job is null)
        {
            return new CancelJobResult(jobId, CancelJobStatus.NotFound);
        }

        if (job.Status is IndexingJobStatus.Completed or IndexingJobStatus.PartiallyCompleted or IndexingJobStatus.Failed or IndexingJobStatus.TimedOut or IndexingJobStatus.Canceled)
        {
            return new CancelJobResult(jobId, CancelJobStatus.AlreadyFinished);
        }

        if (job.Status == IndexingJobStatus.Pending)
        {
            await _jobRepository.UpdateAsync(jobId, current =>
            {
                current.Status = IndexingJobStatus.Canceled;
                current.CancelRequested = true;
                current.UpdatedAt = _clock.UtcNow;
                current.CompletedAt = _clock.UtcNow;
                current.LastError = "Canceled by user before processing.";
                return true;
            }, cancellationToken);

            await UpdateSourceStatusAsync(job.SourceId, job.Id, IndexingJobStatus.Canceled, "Canceled by user.", cancellationToken);
            return new CancelJobResult(jobId, CancelJobStatus.Canceled);
        }

        await _jobRepository.UpdateAsync(jobId, current =>
        {
            current.CancelRequested = true;
            current.UpdatedAt = _clock.UtcNow;
            return true;
        }, cancellationToken);

        if (!string.IsNullOrWhiteSpace(job.ExternalJobId))
        {
            await _searchEngineClient.CancelIndexingAsync(job.ExternalJobId, cancellationToken);
        }

        _logger.LogInformation("Cancel requested for in-progress job {JobId}, correlation {CorrelationId}", jobId, correlationId);
        return new CancelJobResult(jobId, CancelJobStatus.CancelRequested);
    }

    public async Task<SearchResult> SearchAsync(string query, int limit, string correlationId, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Search requested: query='{Query}', correlation='{CorrelationId}'", query, correlationId);
        var response = await _searchEngineClient.SearchAsync(query.Trim(), Math.Clamp(limit, 1, 100), correlationId, cancellationToken);
        var hits = response.Hits.Select(hit => new SearchHit(hit.SourceName, hit.FilePath, hit.Snippet)).ToArray();
        return new SearchResult(query.Trim(), hits, _clock.UtcNow);
    }

    public async Task ProcessJobAsync(Guid jobId, CancellationToken cancellationToken)
    {
        var job = await _jobRepository.GetAsync(jobId, cancellationToken);
        if (job is null || job.Status != IndexingJobStatus.Pending)
        {
            return;
        }

        await _jobRepository.UpdateAsync(jobId, current =>
        {
            current.Status = IndexingJobStatus.InProgress;
            current.Attempt++;
            current.UpdatedAt = _clock.UtcNow;
            return true;
        }, cancellationToken);

        var currentJob = await _jobRepository.GetAsync(jobId, cancellationToken);
        if (currentJob is null)
        {
            return;
        }

        if (currentJob.CancelRequested)
        {
            await MarkCanceledAsync(currentJob, "Canceled by user.", cancellationToken);
            return;
        }

        var source = await _sourceRepository.GetAsync(currentJob.SourceId, cancellationToken);
        if (source is null)
        {
            await MarkFailedAsync(currentJob, "Source not found.", false, cancellationToken);
            return;
        }

        try
        {
            var response = await _searchEngineClient.StartIndexingAsync(new SearchEngineIndexRequest(
                source.Id,
                source.Name,
                source.Location,
                currentJob.Files,
                currentJob.ForceReindex,
                currentJob.CorrelationId), cancellationToken);

            await _jobRepository.UpdateAsync(jobId, mutable =>
            {
                mutable.ExternalJobId = response.ExternalJobId;
                mutable.UpdatedAt = _clock.UtcNow;
                return true;
            }, cancellationToken);

            if (response.Outcome == SearchEngineIndexOutcome.Success)
            {
                await MarkCompletedAsync(currentJob.SourceId, jobId, IndexingJobStatus.Completed, null, cancellationToken);
                return;
            }

            if (response.Outcome == SearchEngineIndexOutcome.Partial)
            {
                await MarkCompletedAsync(currentJob.SourceId, jobId, IndexingJobStatus.PartiallyCompleted, response.ErrorMessage, cancellationToken);
                return;
            }

            await MarkFailedAsync(currentJob, response.ErrorMessage ?? "Search engine reported failure.", false, cancellationToken);
        }
        catch (TimeoutException ex)
        {
            await MarkFailedAsync(currentJob, ex.Message, retryable: true, cancellationToken, timedOutWhenNoRetry: true);
        }
        catch (Exception ex)
        {
            await MarkFailedAsync(currentJob, ex.Message, retryable: true, cancellationToken);
        }
    }

    private async Task MarkCompletedAsync(Guid sourceId, Guid jobId, IndexingJobStatus status, string? note, CancellationToken cancellationToken)
    {
        await _jobRepository.UpdateAsync(jobId, mutable =>
        {
            mutable.Status = status;
            mutable.LastError = note;
            mutable.UpdatedAt = _clock.UtcNow;
            mutable.CompletedAt = _clock.UtcNow;
            return true;
        }, cancellationToken);

        await UpdateSourceStatusAsync(sourceId, jobId, status, note, cancellationToken);
    }

    private async Task MarkCanceledAsync(IndexingJobRecord job, string note, CancellationToken cancellationToken)
    {
        await _jobRepository.UpdateAsync(job.Id, mutable =>
        {
            mutable.Status = IndexingJobStatus.Canceled;
            mutable.LastError = note;
            mutable.UpdatedAt = _clock.UtcNow;
            mutable.CompletedAt = _clock.UtcNow;
            return true;
        }, cancellationToken);

        await UpdateSourceStatusAsync(job.SourceId, job.Id, IndexingJobStatus.Canceled, note, cancellationToken);
    }

    private async Task MarkFailedAsync(IndexingJobRecord job, string error, bool retryable, CancellationToken cancellationToken, bool timedOutWhenNoRetry = false)
    {
        var latest = await _jobRepository.GetAsync(job.Id, cancellationToken);
        if (latest is null)
        {
            return;
        }

        if (latest.CancelRequested)
        {
            await MarkCanceledAsync(latest, "Canceled by user.", cancellationToken);
            return;
        }

        var shouldRetry = retryable && latest.Attempt < latest.MaxAttempts;
        if (shouldRetry)
        {
            await _jobRepository.UpdateAsync(job.Id, mutable =>
            {
                mutable.Status = IndexingJobStatus.Pending;
                mutable.LastError = $"Attempt {mutable.Attempt} failed: {error}";
                mutable.UpdatedAt = _clock.UtcNow;
                return true;
            }, cancellationToken);

            if (_options.RetryBackoffMs > 0)
            {
                await Task.Delay(_options.RetryBackoffMs, cancellationToken);
            }

            await _queue.EnqueueAsync(job.Id, cancellationToken);
            _logger.LogWarning("Retrying job {JobId}; attempt {Attempt}/{MaxAttempts}", latest.Id, latest.Attempt, latest.MaxAttempts);
            return;
        }

        var finalStatus = timedOutWhenNoRetry ? IndexingJobStatus.TimedOut : IndexingJobStatus.Failed;
        await _jobRepository.UpdateAsync(job.Id, mutable =>
        {
            mutable.Status = finalStatus;
            mutable.LastError = error;
            mutable.UpdatedAt = _clock.UtcNow;
            mutable.CompletedAt = _clock.UtcNow;
            return true;
        }, cancellationToken);

        await UpdateSourceStatusAsync(latest.SourceId, latest.Id, finalStatus, error, cancellationToken);
    }

    private async Task UpdateSourceStatusAsync(Guid sourceId, Guid jobId, IndexingJobStatus status, string? error, CancellationToken cancellationToken)
    {
        await _sourceRepository.UpdateAsync(sourceId, source =>
        {
            source.LastJobId = jobId;
            source.LastJobStatus = status;
            source.LastError = error;
            source.UpdatedAt = _clock.UtcNow;
            if (status is IndexingJobStatus.Completed or IndexingJobStatus.PartiallyCompleted)
            {
                source.LastIndexedAt = _clock.UtcNow;
            }

            return true;
        }, cancellationToken);
    }

    private static IReadOnlyCollection<string> NormalizeFiles(IReadOnlyCollection<string>? files)
    {
        return (files ?? Array.Empty<string>())
            .Where(static file => !string.IsNullOrWhiteSpace(file))
            .Select(static file => file.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static string ComputeRequestHash(Guid? sourceId, string sourceName, string sourceLocation, IReadOnlyCollection<string> files, bool forceReindex)
    {
        var normalizedSourceId = sourceId?.ToString("N") ?? "auto";
        var normalized = $"{normalizedSourceId}|{sourceName.Trim()}|{sourceLocation.Trim()}|{string.Join(';', files.OrderBy(static x => x, StringComparer.OrdinalIgnoreCase))}|{forceReindex}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        return Convert.ToHexString(bytes);
    }
}
