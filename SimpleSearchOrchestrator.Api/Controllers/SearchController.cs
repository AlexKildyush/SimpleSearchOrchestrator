using Microsoft.AspNetCore.Mvc;
using SimpleSearchOrchestrator.Api.Contracts;
using SimpleSearchOrchestrator.Api.Middleware;
using SimpleSearchOrchestrator.Application.Abstractions;

namespace SimpleSearchOrchestrator.Api.Controllers;

[ApiController]
[Route("api/search")]
public sealed class SearchController : ControllerBase
{
    private readonly IIndexingOrchestrator _orchestrator;

    public SearchController(IIndexingOrchestrator orchestrator)
    {
        _orchestrator = orchestrator;
    }

    [HttpGet]
    public async Task<IActionResult> Search([FromQuery(Name = "q")] string query, [FromQuery] int? limit, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return BadRequest(new ApiError("validation_error", "Query parameter 'q' is required."));
        }

        var correlationId = CorrelationIdAccessor.GetOrCreate(HttpContext);

        try
        {
            var result = await _orchestrator.SearchAsync(query, limit ?? 10, correlationId, cancellationToken);
            return Ok(SearchResponse.From(result));
        }
        catch (TimeoutException)
        {
            return StatusCode(StatusCodes.Status504GatewayTimeout);
        }
        catch (Exception)
        {
            return StatusCode(StatusCodes.Status502BadGateway);
        }
    }
}
