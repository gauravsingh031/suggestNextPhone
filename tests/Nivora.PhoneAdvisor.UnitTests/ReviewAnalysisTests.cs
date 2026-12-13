using Nivora.PhoneAdvisor.Application.Dtos;
using Nivora.PhoneAdvisor.Application.Services;

namespace Nivora.PhoneAdvisor.UnitTests;

public sealed class ReviewAnalysisTests
{
    [Fact]
    public async Task AnalyzeAsync_DeduplicatesReviewsAndPreservesEvidence()
    {
        var provider = new RuleBasedAnalysisProvider();
        var review = new ReviewDto(
            "YouTube",
            "video-1",
            "https://www.youtube.com/watch?v=video-1",
            "Excellent camera and battery",
            "Battery life is excellent, but the phone heats during gaming.",
            null,
            null,
            DateTimeOffset.UtcNow);

        var result = await provider.AnalyzeAsync([review, review], CancellationToken.None);

        Assert.Single(result.Reviews);
        Assert.All(result.Categories, category =>
            Assert.InRange(category.Confidence, 0, 1));
        Assert.Contains(result.Categories,
            category => category.Category == "Battery" &&
                        category.SupportingEvidence.Any(evidence => evidence.Contains(review.SourceUrl, StringComparison.Ordinal)));
    }

    [Fact]
    public async Task AnalyzeAsync_ReportsInsufficientEvidenceForUnrelatedText()
    {
        var provider = new RuleBasedAnalysisProvider();
        var review = new ReviewDto(
            "YouTube",
            "video-2",
            "https://www.youtube.com/watch?v=video-2",
            "Unboxing",
            "Packaging and accessories are shown.",
            null,
            null,
            DateTimeOffset.UtcNow);

        var result = await provider.AnalyzeAsync([review], CancellationToken.None);

        Assert.All(result.Categories,
            category => Assert.Equal("Insufficient review evidence", category.Summary));
    }

    [Fact]
    public async Task AnalyzeAsync_DetectsContradictoryHeatingEvidence()
    {
        var provider = new RuleBasedAnalysisProvider();
        var reviews = new[]
        {
            new ReviewDto("YouTube", "1", "https://example.com/1", "Cooling", "The phone stays cool and heating is minimal.", null, null, DateTimeOffset.UtcNow),
            new ReviewDto("YouTube", "2", "https://example.com/2", "Heating", "Heating is bad during gaming.", null, null, DateTimeOffset.UtcNow)
        };

        var result = await provider.AnalyzeAsync(reviews, CancellationToken.None);
        var heating = Assert.Single(result.Categories, x => x.Category == "Heating");

        Assert.True(heating.PositiveCount == 1 && heating.NegativeCount == 1);
    }
}
