using System.Text.RegularExpressions;
using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Application.Services;

/// <summary>One sentiment observation about a category, tied to a quote from a specific review.</summary>
public sealed record ReviewObservation(
    int ReviewIndex,
    string Category,
    string Sentiment,
    decimal Confidence,
    string Quote);

/// <summary>Turns per-review observations into category results. Shared by rule-based and AI analysis.</summary>
public static partial class ReviewAggregator
{
    public const string Positive = "positive";
    public const string Negative = "negative";
    public const string Neutral = "neutral";

    /// <summary>Removes repeated reviews (same source id, or identical text copy-pasted under different ids).</summary>
    public static IReadOnlyList<ReviewDto> Deduplicate(IReadOnlyList<ReviewDto> reviews)
    {
        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenText = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<ReviewDto>();
        foreach (var review in reviews)
        {
            var idKey = $"{review.Source}|{review.ExternalReviewId ?? review.SourceUrl}";
            var text = WhitespaceRegex().Replace(review.Content, " ").Trim().ToLowerInvariant();
            if (!seenIds.Add(idKey)) continue;
            if (text.Length >= 20 && !seenText.Add($"{review.Source}|{text}")) continue;
            result.Add(review);
        }
        return result;
    }

    public static IReadOnlyList<ReviewCategoryResult> Build(
        IReadOnlyList<ReviewDto> reviews,
        IReadOnlyCollection<ReviewObservation> observations,
        decimal confidenceCap)
    {
        return ReviewAspectLexicon.Categories.Select(category =>
        {
            var byReview = observations
                .Where(o => o.Category == category && o.ReviewIndex >= 0 && o.ReviewIndex < reviews.Count)
                .GroupBy(o => o.ReviewIndex)
                .OrderBy(g => g.Key)
                .ToList();

            if (byReview.Count == 0)
                return new ReviewCategoryResult(category, 0, 0, 0, 0m, [], "Insufficient review evidence", []);

            int positive = 0, negative = 0, neutral = 0, mixed = 0;
            var evidence = new List<EvidenceDto>();
            var confidences = new List<decimal>();

            foreach (var group in byReview)
            {
                // A review counts once per category, however many sentences mention it.
                var pos = group.Count(o => o.Sentiment == Positive);
                var neg = group.Count(o => o.Sentiment == Negative);
                string sentiment;
                if (pos > neg) { sentiment = Positive; positive++; }
                else if (neg > pos) { sentiment = Negative; negative++; }
                else { sentiment = Neutral; neutral++; if (pos > 0) mixed++; }

                confidences.Add(group.Average(o => o.Confidence));
                var review = reviews[group.Key];
                foreach (var o in group.Take(2))
                    evidence.Add(new EvidenceDto(review.Source, review.SourceUrl, o.Sentiment, Clip(o.Quote)));
            }

            var count = positive + negative + neutral;
            var contradictory = positive > 0 && negative > 0;
            var confidence = Math.Min(confidenceCap, 0.25m + count * 0.1m)
                             * (0.6m + 0.4m * confidences.Average());
            if (contradictory) confidence *= 0.8m;
            confidence = Math.Round(Math.Clamp(confidence, 0m, 1m), 2);

            var summary = $"{count} supporting review{(count == 1 ? "" : "s")}: {positive} positive, {negative} negative, {neutral} neutral" +
                          (mixed > 0 ? $" ({mixed} mixed)" : "") +
                          (contradictory ? "; reviewers disagree" : "");

            var items = evidence.DistinctBy(e => (e.SourceUrl, e.Quote)).Take(10).ToList();
            return new ReviewCategoryResult(
                category, positive, negative, neutral, confidence,
                items.Select(e => e.SourceUrl).Distinct().ToList(),
                summary, items);
        }).ToList();
    }

    private static string Clip(string quote) =>
        quote.Length <= 200 ? quote : quote[..200].TrimEnd() + "…";

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
