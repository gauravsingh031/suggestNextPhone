using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Application.Abstractions;

public interface IExtensionService
{
    Task<ExtensionPhoneDto?> IdentifyAsync(
        IdentifyPhoneRequest request,
        CancellationToken cancellationToken);

    Task<ExtensionPhoneDto?> GetRecommendationAsync(
        Guid smartphoneId,
        CancellationToken cancellationToken);
}
