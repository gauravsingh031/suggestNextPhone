using Microsoft.AspNetCore.Mvc;
using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Api.Controllers;

[ApiController]
[Route("api/smartphones")]
public sealed class SmartphonesController(ISmartphoneService service) : ControllerBase
{
    [HttpGet]
    [HttpGet("search")]
    public async Task<ActionResult<PagedResultDto<SmartphoneSummaryDto>>> Search(
        [FromQuery] string? model,
        [FromQuery] Guid? brandId,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] int? ramGb,
        [FromQuery] int? storageGb,
        [FromQuery] string? processor,
        [FromQuery] string? operatingSystem,
        [FromQuery] int? releaseYear,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string sort = "price",
        CancellationToken cancellationToken = default)
    {
        var request = new SmartphoneSearchRequest(
            model, brandId, minPrice, maxPrice, ramGb, storageGb,
            processor, operatingSystem, releaseYear, page, pageSize, sort);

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

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        [FromServices] ISmartphoneRepository repository,
        Guid id,
        CancellationToken cancellationToken)
    {
        var phone = await repository.GetByIdAsync(id, cancellationToken);
        return phone is null
            ? NotFound(new { error = "not_found", message = "Smartphone was not found." })
            : Ok(phone);
    }

    [HttpGet("{id:guid}/detail")]
    public async Task<IActionResult> GetDetail(
        [FromServices] ISmartphoneRepository repository,
        Guid id,
        CancellationToken cancellationToken)
    {
        var phone = await repository.GetDetailByIdAsync(id, cancellationToken);
        return phone is null
            ? NotFound(new { error = "not_found", message = "Smartphone was not found." })
            : Ok(phone);
    }

    [HttpGet("{id:guid}/prices")]
    public async Task<IActionResult> GetPrices(
        [FromServices] ISmartphoneRepository repository,
        Guid id,
        CancellationToken cancellationToken)
    {
        var phone = await repository.GetDetailByIdAsync(id, cancellationToken);
        return phone is null
            ? NotFound(new { error = "not_found", message = "Smartphone was not found." })
            : Ok(phone.Prices);
    }
}
