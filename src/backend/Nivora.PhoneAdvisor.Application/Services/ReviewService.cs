using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Application.Services;

public sealed class ReviewService(
    IReviewProvider reviewProvider,
    IAiAnalysisProvider analysisProvider,
    ISmartphoneRepository smartphoneRepository) : IReviewService
{
    public async Task<ReviewAnalysisResult> SearchAsync(
        ReviewSearchRequest request,
        CancellationToken cancellationToken)
    {
        string model;
        if (request.SmartphoneId.HasValue)
        {
            var phone = await smartphoneRepository.GetByIdAsync(request.SmartphoneId.Value, cancellationToken);
            if (phone is null)
                throw new KeyNotFoundException("Smartphone was not found.");
            model = $"{phone.Brand} {phone.Model}";
        }
        else
        {
            model = request.SmartphoneModel?.Trim() ?? string.Empty;
        }

        if (string.IsNullOrWhiteSpace(model))
            throw new ArgumentException("A smartphone model or ID is required.");
        if (model.Length > 200)
            throw new ArgumentException("Smartphone model cannot exceed 200 characters.");

        var reviews = await reviewProvider.SearchReviewsAsync(model, cancellationToken);
        return await analysisProvider.AnalyzeReviewsAsync(reviews, cancellationToken);
    }

    public async Task<IReadOnlyList<ReviewCategoryResult>> GetInsightsAsync(
        Guid smartphoneId,
        CancellationToken cancellationToken)
    {
        var phone = await smartphoneRepository.GetByIdAsync(smartphoneId, cancellationToken);
        if (phone is null) throw new KeyNotFoundException("Smartphone was not found.");

        var reviews = await reviewProvider.SearchReviewsAsync(
            $"{phone.Brand} {phone.Model}",
            cancellationToken);
        var analysis = await analysisProvider.AnalyzeReviewsAsync(reviews, cancellationToken);
        return analysis.Categories;
    }
}
