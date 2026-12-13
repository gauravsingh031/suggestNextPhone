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

    /// <summary>Returns stored reviews only; does not call external providers.</summary>
    Task<IReadOnlyList<ReviewDto>> GetReviewsAsync(
        Guid smartphoneId,
        CancellationToken cancellationToken);
}
