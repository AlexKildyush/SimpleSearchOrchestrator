using Microsoft.AspNetCore.Mvc;
using SimpleSearchOrchestrator.Api.Contracts;
using SimpleSearchOrchestrator.Api.Middleware;
using SimpleSearchOrchestrator.Application.Abstractions;
using SimpleSearchOrchestrator.Application.Exceptions;
using SimpleSearchOrchestrator.Application.Models;

namespace SimpleSearchOrchestrator.Api.Controllers;

[ApiController]
[Route("api/indexing")]
public sealed class IndexingController : ControllerBase
{
    private readonly IIndexingOrchestrator _orchestrator;

    public IndexingController(IIndexingOrchestrator orchestrator)
    {
        _orchestrator = orchestrator;
    }

    [HttpPost("jobs")]
    public async Task<IActionResult> SubmitJob([FromBody] SubmitIndexingRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.SourceName) || string.IsNullOrWhiteSpace(request.SourceLocation))
        {
            return BadRequest(new ApiError("validation_error", "SourceName and SourceLocation are required."));
        }

        var idempotencyKey = HttpContext.Request.Headers.TryGetValue("Idempotency-Key", out var key) ? key.ToString() : null;
        var correlationId = CorrelationIdAccessor.GetOrCreate(HttpContext);

        var command = new SubmitIndexingCommand(
            request.SourceId,
            request.SourceName,
            request.SourceLocation,
            request.Files,
            request.ForceReindex);

        try
        {
            var result = await _orchestrator.SubmitIndexingAsync(command, idempotencyKey, correlationId, cancellationToken);
            return Accepted($"/api/indexing/jobs/{result.Job.Id}", SubmitIndexingResponse.From(result));
        }
        catch (IdempotencyConflictException ex)
        {
            return Conflict(new ApiError("idempotency_conflict", ex.Message));
        }
    }

    [HttpGet("jobs/{jobId:guid}")]
    public async Task<IActionResult> GetJob([FromRoute] Guid jobId, CancellationToken cancellationToken)
    {
        var job = await _orchestrator.GetJobAsync(jobId, cancellationToken);
        return job is null ? NotFound() : Ok(IndexingJobResponse.From(job));
    }

    [HttpPost("jobs/{jobId:guid}/cancel")]
    public async Task<IActionResult> CancelJob([FromRoute] Guid jobId, CancellationToken cancellationToken)
    {
        var correlationId = CorrelationIdAccessor.GetOrCreate(HttpContext);
        var result = await _orchestrator.CancelJobAsync(jobId, correlationId, cancellationToken);

        if (result.Status == CancelJobStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == CancelJobStatus.AlreadyFinished)
        {
            return Conflict(new ApiError("already_finished", "Job is already finished and cannot be canceled."));
        }

        return Ok(new CancelJobResponse(result.JobId, result.Status.ToString()));
    }

    [HttpPost("reindex/{sourceId:guid}")]
    public async Task<IActionResult> Reindex([FromRoute] Guid sourceId, CancellationToken cancellationToken)
    {
        var source = await _orchestrator.GetSourceAsync(sourceId, cancellationToken);
        if (source is null)
        {
            return NotFound();
        }

        var idempotencyKey = HttpContext.Request.Headers.TryGetValue("Idempotency-Key", out var key) ? key.ToString() : null;
        var correlationId = CorrelationIdAccessor.GetOrCreate(HttpContext);

        try
        {
            var command = new SubmitIndexingCommand(source.Id, source.Name, source.Location, Array.Empty<string>(), true);
            var result = await _orchestrator.SubmitIndexingAsync(command, idempotencyKey, correlationId, cancellationToken);
            return Accepted($"/api/indexing/jobs/{result.Job.Id}", SubmitIndexingResponse.From(result));
        }
        catch (IdempotencyConflictException ex)
        {
            return Conflict(new ApiError("idempotency_conflict", ex.Message));
        }
    }
}
