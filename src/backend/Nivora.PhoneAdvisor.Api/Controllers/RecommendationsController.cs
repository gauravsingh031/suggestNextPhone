using Microsoft.AspNetCore.Mvc;
using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Api.Controllers;

[ApiController]
[Route("api")]
public sealed class RecommendationsController(IRecommendationService service) : ControllerBase
{
    [HttpPost("recommendations/search")]
    public async Task<ActionResult<IReadOnlyList<RecommendationDto>>> Search(
        [FromBody] RecommendationSearchRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await service.SearchAsync(request, cancellationToken);
            return Ok(result);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return BadRequest(new { error = "invalid_request", message = exception.Message });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = "invalid_request", message = exception.Message });
        }
    }

    [HttpPost("smartphones/compare")]
    public async Task<ActionResult<IReadOnlyList<SmartphoneSummaryDto>>> Compare(
        [FromBody] ComparisonRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await service.CompareAsync(request, cancellationToken);
            return Ok(result);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return BadRequest(new { error = "invalid_request", message = exception.Message });
        }
    }
}
