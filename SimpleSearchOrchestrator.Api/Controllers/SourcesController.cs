using Microsoft.AspNetCore.Mvc;
using SimpleSearchOrchestrator.Api.Contracts;
using SimpleSearchOrchestrator.Application.Abstractions;

namespace SimpleSearchOrchestrator.Api.Controllers;

[ApiController]
[Route("api/sources")]
public sealed class SourcesController : ControllerBase
{
    private readonly IIndexingOrchestrator _orchestrator;

    public SourcesController(IIndexingOrchestrator orchestrator)
    {
        _orchestrator = orchestrator;
    }

    [HttpGet("{sourceId:guid}")]
    public async Task<IActionResult> GetSource([FromRoute] Guid sourceId, CancellationToken cancellationToken)
    {
        var source = await _orchestrator.GetSourceAsync(sourceId, cancellationToken);
        return source is null ? NotFound() : Ok(SourceResponse.From(source));
    }
}
