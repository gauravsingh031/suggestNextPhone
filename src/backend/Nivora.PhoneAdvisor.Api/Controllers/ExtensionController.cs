using Microsoft.AspNetCore.Mvc;
using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Api.Controllers;

[ApiController]
[Route("api/extension")]
public sealed class ExtensionController(IExtensionService extensionService) : ControllerBase
{
    [HttpPost("identify-phone")]
    public async Task<IActionResult> Identify(
        [FromBody] IdentifyPhoneRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await extensionService.IdentifyAsync(request, cancellationToken);
            return result is null
                ? NotFound(new { error = "unknown_phone", message = "No reliable phone match was found." })
                : Ok(result);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = "invalid_request", message = exception.Message });
        }
    }

    [HttpGet("recommendations/{smartphoneId:guid}")]
    public async Task<IActionResult> Recommendations(
        Guid smartphoneId,
        CancellationToken cancellationToken)
    {
        var result = await extensionService.GetRecommendationAsync(smartphoneId, cancellationToken);
        return result is null
            ? NotFound(new { error = "not_found", message = "Smartphone was not found." })
            : Ok(result);
    }
}
