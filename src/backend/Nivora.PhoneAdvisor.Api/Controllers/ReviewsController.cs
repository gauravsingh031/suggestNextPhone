using Microsoft.AspNetCore.Mvc;
using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Api.Controllers;

[ApiController]
[Route("api")]
public sealed class ReviewsController(IReviewService reviewService) : ControllerBase
{
    [HttpPost("reviews/search")]
    public async Task<ActionResult<ReviewAnalysisResult>> Search(
        [FromBody] ReviewSearchRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await reviewService.SearchAsync(request, cancellationToken);
            return Ok(result);
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { error = "not_found", message = exception.Message });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = "invalid_request", message = exception.Message });
        }
    }

    [HttpGet("smartphones/{id:guid}/reviews")]
    public async Task<IActionResult> GetReviews(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await reviewService.GetReviewsAsync(id, cancellationToken));
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { error = "not_found", message = exception.Message });
        }
    }

    [HttpGet("smartphones/{id:guid}/insights")]
    public async Task<IActionResult> GetInsights(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await reviewService.GetInsightsAsync(id, cancellationToken));
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { error = "not_found", message = exception.Message });
        }
    }
}
