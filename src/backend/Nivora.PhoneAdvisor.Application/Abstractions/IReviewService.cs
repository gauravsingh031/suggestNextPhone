using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Application.Abstractions;

public interface IReviewService
{
    Task<ReviewAnalysisResult> SearchAsync(
        ReviewSearchRequest request,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ReviewCategoryResult>> GetInsightsAsync(
        Guid smartphoneId,
        CancellationToken cancellationToken);
}
