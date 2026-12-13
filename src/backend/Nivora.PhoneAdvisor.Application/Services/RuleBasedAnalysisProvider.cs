using System.Text.RegularExpressions;
using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Application.Services;

/// <summary>
/// Deterministic keyword/lexicon analysis. It works per clause (so "great battery, but it heats"
/// is split), handles simple negation, counts each review once per category and keeps the
/// quoted sentence as evidence. It is a basic heuristic, not equivalent to AI analysis.
/// </summary>
public sealed partial class RuleBasedAnalysisProvider : IAiAnalysisProvider, IReviewAnalysisService
{
    public const string Mode = "Basic keyword analysis (not AI)";
    private const decimal ConfidenceCap = 0.7m;

    private static Regex R(string pattern) =>
        new(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex ClauseSplit = R(
        @"(?<=[.!?;\n])\s+|\s*,?\s+\b(?:but|however|although|though|yet|whereas)\b\s+");

    private static readonly Regex PositiveTerms = R(
        @"\b(excellent|good|great|best|amazing|awesome|superb|stellar|impressive|smooth|fast|snappy|sharp|bright|vibrant|solid|sturdy|premium|reliable|stable|nice|fantastic|love|loved|perfect|crisp|accurate|decent|brilliant|strong|minimal|negligible|cool|lasts?|lasting|all[- ]day|day[- ]long|more than a day|two days|2 days)\b");

    // Unconditionally negative words (still flipped by a preceding negator, e.g. "not hot").
    private static readonly Regex NegativeTerms = R(
        @"\b(bad|poor|terrible|awful|horrible|worst|worse|disappointing|disappointed|mediocre|weak|slow|laggy|stutter\w*|buggy|crash\w*|drains?|draining|dim|grainy|blurry|noisy|flimsy|cheap|creak\w*|unreliable|unstable|overheat\w*|heats|heated|hot|warm|lacking|lacks)\b");

    // Nouns that are negative on their own ("heating is bad") but neutral/positive when
    // qualified ("heating is minimal", "no heating"). Counted only when nothing else offsets them.
    private static readonly Regex ProblemNouns = R(
        @"\b(heat|heating|lag|lags|issues?|problems?|bugs?|glitch\w*|bloatware|ads|complaints?)\b");

    private static readonly Regex Negators = R(
        @"^(no|not|never|without|hardly|barely|zero|nothing|cannot|isn'?t|doesn'?t|don'?t|didn'?t|wasn'?t|aren'?t|can'?t|won'?t)$");

    private static readonly Regex TokenRegex = R(@"[a-z0-9']+");

    public Task<ReviewAnalysisResult> AnalyzeAsync(
        IReadOnlyList<ReviewDto> reviews,
        CancellationToken cancellationToken) =>
        AnalyzeReviewsAsync(reviews, cancellationToken);

    public Task<ReviewAnalysisResult> AnalyzeReviewsAsync(
        IReadOnlyList<ReviewDto> reviews,
        CancellationToken cancellationToken)
    {
        var unique = ReviewAggregator.Deduplicate(reviews);
        var observations = new List<ReviewObservation>();

        for (var index = 0; index < unique.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var review = unique[index];
            // Titles of comment-sourced reviews are the video title; counting them for every comment
            // would inflate support, so the body is analysed and the title only if there is no body.
            var text = string.IsNullOrWhiteSpace(review.Content) ? review.Title : review.Content;

            foreach (var clause in ClauseSplit.Split(text).Select(c => c.Trim()).Where(c => c.Length > 0))
            {
                var categories = ReviewAspectLexicon.CategoriesMentionedIn(clause).ToList();
                if (categories.Count == 0) continue;
                var sentiment = ScoreClause(clause);
                observations.AddRange(categories.Select(category =>
                    new ReviewObservation(index, category, sentiment, 1m, clause)));
            }
        }

        var categoryResults = ReviewAggregator.Build(unique, observations, ConfidenceCap);
        return Task.FromResult(new ReviewAnalysisResult(Mode, categoryResults, unique, IsBasicAnalysis: true));
    }

    internal static string ScoreClause(string clause)
    {
        var lower = clause.ToLowerInvariant();
        var tokens = TokenRegex.Matches(lower).Select(m => m.Value).ToList();
        int positive = 0, negative = 0;
        var hasNegatedOrPositive = false;
        var problemNounHits = 0;

        for (var i = 0; i < tokens.Count; i++)
        {
            var token = tokens[i];
            var negated = Enumerable.Range(Math.Max(0, i - 3), i - Math.Max(0, i - 3))
                .Any(j => Negators.IsMatch(tokens[j]));

            if (PositiveTerms.IsMatch(token))
            {
                if (negated) negative++; else positive++;
                hasNegatedOrPositive = true;
            }
            else if (NegativeTerms.IsMatch(token))
            {
                if (negated) { positive++; hasNegatedOrPositive = true; } else negative++;
            }
            else if (ProblemNouns.IsMatch(token))
            {
                if (negated) { positive++; hasNegatedOrPositive = true; } else problemNounHits++;
            }
        }

        // Multi-word positives ("more than a day", "all day") are not single tokens.
        if (MultiWordPositive().IsMatch(lower) && !tokens.Any(t => Negators.IsMatch(t)))
        {
            positive++;
            hasNegatedOrPositive = true;
        }

        if (problemNounHits > 0 && !hasNegatedOrPositive)
            negative += problemNounHits;

        if (positive > negative) return ReviewAggregator.Positive;
        if (negative > positive) return ReviewAggregator.Negative;
        return ReviewAggregator.Neutral;
    }

    [GeneratedRegex(@"\b(more than a day|all[- ]day|day[- ]long|two days|2 days)\b", RegexOptions.IgnoreCase)]
    private static partial Regex MultiWordPositive();
}
