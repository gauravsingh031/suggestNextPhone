using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Application.Services;

public sealed class RuleBasedAnalysisProvider : IAiAnalysisProvider, IReviewAnalysisService
{
    private static readonly string[] Categories =
    [
        "Camera", "Battery", "Gaming", "Display", "Software",
        "Heating", "Connectivity", "Build quality", "Long-term ownership"
    ];

    public Task<ReviewAnalysisResult> AnalyzeAsync(
        IReadOnlyList<ReviewDto> reviews,
        CancellationToken cancellationToken) =>
        AnalyzeReviewsAsync(reviews, cancellationToken);

    public Task<ReviewAnalysisResult> AnalyzeReviewsAsync(
        IReadOnlyList<ReviewDto> reviews,
        CancellationToken cancellationToken)
    {
        var uniqueReviews = reviews
            .GroupBy(review => $"{review.Source}|{review.ExternalReviewId}|{review.SourceUrl}")
            .Select(group => group.First())
            .ToList();

        var categories = Categories.Select(category =>
        {
            var positive = 0;
            var negative = 0;
            var neutral = 0;
            var evidence = new List<string>();

            foreach (var review in uniqueReviews)
            {
                if (!review.Content.Contains(categoryKeyword(category), StringComparison.OrdinalIgnoreCase) &&
                    !review.Title.Contains(categoryKeyword(category), StringComparison.OrdinalIgnoreCase))
                    continue;

                var text = $"{review.Title}. {review.Content}";
                var sentiment = GetSentiment(text, category);
                if (sentiment == "positive") positive++;
                else if (sentiment == "negative") negative++;
                else neutral++;

                evidence.Add($"{review.Source}: {review.SourceUrl}");
            }

            var count = positive + negative + neutral;
            var summary = count == 0
                ? "Insufficient review evidence"
                : $"{positive} positive, {negative} negative, and {neutral} neutral observations";
            var confidence = count == 0
                ? 0m
                : Math.Round(Math.Min(0.95m, 0.3m + count * 0.1m), 2);

            return new ReviewCategoryResult(
                category,
                positive,
                negative,
                neutral,
                confidence,
                evidence.Distinct().Take(10).ToList(),
                summary);
        }).ToList();

        return Task.FromResult(new ReviewAnalysisResult(
            "Rule-based deterministic analysis",
            categories,
            uniqueReviews));
    }

    private static string categoryKeyword(string category) => category switch
    {
        "Camera" => "camera",
        "Battery" => "battery",
        "Gaming" => "gaming",
        "Display" => "display",
        "Software" => "software",
        "Heating" => "heat",
        "Connectivity" => "network",
        "Build quality" => "build",
        "Long-term ownership" => "long-term",
        _ => category
    };

    private static string GetSentiment(string text, string category)
    {
        var positiveTerms = new[] { "excellent", "good", "great", "best", "amazing", "positive", "smooth", "fast", "excellent battery", "day-long", "cool", "minimal", "low heat" };
        var negativeTerms = new[] { "bad", "poor", "heats", "heating", "warm", "bug", "issue", "problem", "drain", "slow", "disappointing" };
        var positive = positiveTerms.Count(term => text.Contains(term, StringComparison.OrdinalIgnoreCase));
        var negative = negativeTerms.Count(term => text.Contains(term, StringComparison.OrdinalIgnoreCase));
        if (positive > negative) return "positive";
        if (negative > positive) return "negative";
        return "neutral";
    }
}
