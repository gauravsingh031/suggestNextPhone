using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Application.Abstractions;

public interface IReviewProvider
{
    /// <summary>Retrieves reviews and reports a clear status (never fabricated data).</summary>
    Task<ReviewSearchOutcome> SearchAsync(
        string smartphoneModel,
        CancellationToken cancellationToken);

    async Task<IReadOnlyList<ReviewDto>> SearchReviewsAsync(
        string smartphoneModel,
        CancellationToken cancellationToken) =>
        (await SearchAsync(smartphoneModel, cancellationToken)).Reviews;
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

public interface IReviewRepository
{
    Task<DateTimeOffset?> GetLatestRetrievalAsync(Guid smartphoneId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ReviewDto>> GetAsync(Guid smartphoneId, int max, CancellationToken cancellationToken);

    /// <summary>Stores reviews not already stored for the smartphone. Returns the number added.</summary>
    Task<int> AddNewAsync(Guid smartphoneId, IReadOnlyList<ReviewDto> reviews, CancellationToken cancellationToken);

    /// <summary>Replaces the stored category aggregates for the smartphone.</summary>
    Task SaveAnalysisAsync(
        Guid smartphoneId,
        IReadOnlyList<ReviewCategoryResult> categories,
        DateTimeOffset generatedAt,
        CancellationToken cancellationToken);
}

public interface IRecommendationHistoryRepository
{
    Task AddAsync(string searchCriteriaJson, string recommendedSmartphonesJson, CancellationToken cancellationToken);
}
