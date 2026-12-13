using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Application.Abstractions;

public interface IReviewProvider
{
    Task<IReadOnlyList<ReviewDto>> SearchReviewsAsync(
        string smartphoneModel,
        CancellationToken cancellationToken);
}

public interface IAiAnalysisProvider
{
    Task<ReviewAnalysisResult> AnalyzeReviewsAsync(
        IReadOnlyList<ReviewDto> reviews,
        CancellationToken cancellationToken);
}

public interface IReviewAnalysisService
{
    Task<ReviewAnalysisResult> AnalyzeAsync(
        IReadOnlyList<ReviewDto> reviews,
        CancellationToken cancellationToken);
}
