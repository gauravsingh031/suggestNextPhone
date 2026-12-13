using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Application.Abstractions;

public interface ISmartphoneRepository
{
    Task<PagedResultDto<SmartphoneSummaryDto>> SearchAsync(
        SmartphoneSearchRequest request,
        CancellationToken cancellationToken);

    Task<SmartphoneSummaryDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<SmartphoneDetailDto?> GetDetailByIdAsync(Guid id, CancellationToken cancellationToken);
}
