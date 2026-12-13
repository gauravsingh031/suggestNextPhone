using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Application.Abstractions;

public interface ISmartphoneService
{
    Task<PagedResultDto<SmartphoneSummaryDto>> SearchAsync(
        SmartphoneSearchRequest request,
        CancellationToken cancellationToken);
}
