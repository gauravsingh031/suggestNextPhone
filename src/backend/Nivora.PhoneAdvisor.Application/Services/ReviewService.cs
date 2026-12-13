using Microsoft.Extensions.Caching.Memory;
using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Application.Services;

public sealed class ReviewService(
    IReviewProvider reviewProvider,
    IAiAnalysisProvider analysisProvider,
    ISmartphoneRepository smartphoneRepository,
    IReviewRepository reviewRepository,
    IMemoryCache cache) : IReviewService
{
    /// <summary>How long retrieved reviews are considered fresh before the provider is called again.</summary>
    public static readonly TimeSpan FreshFor = TimeSpan.FromHours(24);
    private const int MaxStoredReviewsToAnalyze = 200;

    private sealed record FetchMarker(ReviewProviderStatus Status, string? Message);

    public async Task<ReviewAnalysisResult> SearchAsync(
        ReviewSearchRequest request,
        CancellationToken cancellationToken)
    {
        SmartphoneSummaryDto? phone = null;
        string modelText;

        if (request.SmartphoneId.HasValue)
        {
            phone = await smartphoneRepository.GetByIdAsync(request.SmartphoneId.Value, cancellationToken)
                ?? throw new KeyNotFoundException("Smartphone was not found.");
            modelText = $"{phone.Brand} {phone.Model}";
        }
        else
        {
            modelText = request.SmartphoneModel?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(modelText))
                throw new ArgumentException("A smartphone model or ID is required.");
            if (modelText.Length > 200)
                throw new ArgumentException("Smartphone model cannot exceed 200 characters.");

            // Only a unique match is treated as a known phone; an ambiguous name must not
            // attach reviews to the wrong smartphone.
            var matches = await smartphoneRepository.SearchAsync(
                new SmartphoneSearchRequest(modelText, null, null, null, null, null, null, null, null, 1, 2, "name"),
                cancellationToken);
            if (matches.Items.Count == 1)
            {
                phone = matches.Items[0];
                modelText = $"{phone.Brand} {phone.Model}";
            }
        }

        if (phone is not null)
            return await AnalyzeStoredAsync(phone, modelText, cancellationToken);

        // Unknown phone: nothing to attach stored reviews to, so analyse retrieved reviews without persisting.
        var outcome = await reviewProvider.SearchAsync(modelText, cancellationToken);
        var analysis = await analysisProvider.AnalyzeReviewsAsync(outcome.Reviews, cancellationToken);
        return analysis with
        {
            ProviderStatus = outcome.Status.ToString(),
            ProviderMessage = outcome.Message ?? "Smartphone is not in the catalogue; results are not stored.",
            ReviewsRetrievedAt = outcome.Reviews.Count == 0 ? null : outcome.Reviews.Max(r => r.RetrievedAt)
        };
    }

    public async Task<IReadOnlyList<ReviewCategoryResult>> GetInsightsAsync(
        Guid smartphoneId,
        CancellationToken cancellationToken)
    {
        var phone = await smartphoneRepository.GetByIdAsync(smartphoneId, cancellationToken)
            ?? throw new KeyNotFoundException("Smartphone was not found.");
        var result = await AnalyzeStoredAsync(phone, $"{phone.Brand} {phone.Model}", cancellationToken);
        return result.Categories;
    }

    public async Task<IReadOnlyList<ReviewDto>> GetReviewsAsync(
        Guid smartphoneId,
        CancellationToken cancellationToken)
    {
        if (await smartphoneRepository.GetByIdAsync(smartphoneId, cancellationToken) is null)
            throw new KeyNotFoundException("Smartphone was not found.");
        return await reviewRepository.GetAsync(smartphoneId, MaxStoredReviewsToAnalyze, cancellationToken);
    }

    private async Task<ReviewAnalysisResult> AnalyzeStoredAsync(
        SmartphoneSummaryDto phone,
        string modelText,
        CancellationToken cancellationToken)
    {
        var markerKey = $"reviews:fetch:{phone.Id}";
        var latest = await reviewRepository.GetLatestRetrievalAsync(phone.Id, cancellationToken);
        var fromCache = true;
        FetchMarker marker;

        if (cache.TryGetValue(markerKey, out FetchMarker? cached) && cached is not null)
        {
            marker = cached;
        }
        else if (latest.HasValue && DateTimeOffset.UtcNow - latest.Value < FreshFor)
        {
            marker = new FetchMarker(ReviewProviderStatus.Available, null);
        }
        else
        {
            fromCache = false;
            var outcome = await reviewProvider.SearchAsync(modelText, cancellationToken);
            if (outcome.Reviews.Count > 0)
                await reviewRepository.AddNewAsync(phone.Id, outcome.Reviews, cancellationToken);

            marker = new FetchMarker(outcome.Status, outcome.Message);
            // Remember the attempt (even an empty one) so quota is not spent on every request.
            var ttl = outcome.Status switch
            {
                ReviewProviderStatus.Available => FreshFor,
                ReviewProviderStatus.QuotaExceeded => TimeSpan.FromHours(1),
                ReviewProviderStatus.Unavailable => TimeSpan.FromMinutes(5),
                _ => TimeSpan.Zero // not configured: nothing to protect, re-check on next request
            };
            if (ttl > TimeSpan.Zero) cache.Set(markerKey, marker, ttl);
        }

        var stored = await reviewRepository.GetAsync(phone.Id, MaxStoredReviewsToAnalyze, cancellationToken);
        var analysis = await analysisProvider.AnalyzeReviewsAsync(stored, cancellationToken);
        if (stored.Count > 0)
            await reviewRepository.SaveAnalysisAsync(phone.Id, analysis.Categories, DateTimeOffset.UtcNow, cancellationToken);

        var message = marker.Message;
        if (stored.Count == 0 && marker.Status == ReviewProviderStatus.Available)
            message ??= "No matching reviews were found.";

        return analysis with
        {
            ProviderStatus = marker.Status.ToString(),
            ProviderMessage = message,
            FromCache = fromCache && stored.Count > 0,
            ReviewsRetrievedAt = stored.Count == 0 ? null : stored.Max(r => r.RetrievedAt)
        };
    }
}
