using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Application.Services;

public sealed class SmartphoneService(ISmartphoneRepository repository) : ISmartphoneService
{
    public Task<PagedResultDto<SmartphoneSummaryDto>> SearchAsync(
        SmartphoneSearchRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Page < 1) throw new ArgumentOutOfRangeException(nameof(request.Page));
        if (request.PageSize is < 1 or > 100) throw new ArgumentOutOfRangeException(nameof(request.PageSize));
        if (request.MinPrice.HasValue && request.MinPrice.Value < 0)
            throw new ArgumentOutOfRangeException(nameof(request.MinPrice));
        if (request.MaxPrice.HasValue && request.MaxPrice.Value < 0)
            throw new ArgumentOutOfRangeException(nameof(request.MaxPrice));
        if (request.MinPrice.HasValue && request.MaxPrice.HasValue && request.MinPrice > request.MaxPrice)
            throw new ArgumentException("Minimum price cannot exceed maximum price.");

        return repository.SearchAsync(request, cancellationToken);
    }
}
