using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Application.Abstractions;

public interface IRecommendationService
{
    Task<IReadOnlyList<RecommendationDto>> SearchAsync(
        RecommendationSearchRequest request,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<SmartphoneSummaryDto>> CompareAsync(
        ComparisonRequest request,
        CancellationToken cancellationToken);
}
