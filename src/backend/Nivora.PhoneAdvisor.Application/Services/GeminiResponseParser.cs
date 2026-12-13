using System.Text.Json;
using System.Text.RegularExpressions;
using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Application.Services;

public sealed record ParsedAiObservations(IReadOnlyList<ReviewObservation> Observations, int DroppedCount);

/// <summary>
/// Validates structured model output. Anything that does not match the schema, references an unknown
/// review or category, or quotes text that is not actually in the review is dropped — model output
/// is never trusted as evidence on its own.
/// </summary>
public static partial class GeminiResponseParser
{
    private const int MaxObservations = 500;
    private const int MaxQuoteLength = 300;
    private static readonly HashSet<string> Sentiments = [ReviewAggregator.Positive, ReviewAggregator.Negative, ReviewAggregator.Neutral];

    /// <summary>Returns null when the payload is not valid JSON of the expected shape.</summary>
    public static ParsedAiObservations? Parse(string? payload, IReadOnlyList<ReviewDto> reviews)
    {
        if (string.IsNullOrWhiteSpace(payload)) return null;
        var json = FenceRegex().Replace(payload.Trim(), string.Empty).Trim();

        JsonDocument document;
        try { document = JsonDocument.Parse(json); }
        catch (JsonException) { return null; }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object ||
                !document.RootElement.TryGetProperty("observations", out var items) ||
                items.ValueKind != JsonValueKind.Array)
                return null;

            var normalizedTexts = reviews
                .Select(r => Normalize($"{r.Title} {r.Content}"))
                .ToList();
            var accepted = new List<ReviewObservation>();
            var dropped = 0;

            foreach (var item in items.EnumerateArray())
            {
                if (accepted.Count >= MaxObservations) { dropped++; continue; }
                var observation = TryReadObservation(item, normalizedTexts);
                if (observation is null) dropped++; else accepted.Add(observation);
            }

            return new ParsedAiObservations(accepted, dropped);
        }
    }

    private static ReviewObservation? TryReadObservation(JsonElement item, IReadOnlyList<string> normalizedTexts)
    {
        if (item.ValueKind != JsonValueKind.Object) return null;

        var reviewId = ReadString(item, "reviewId");
        var match = reviewId is null ? null : ReviewIdRegex().Match(reviewId);
        if (match is not { Success: true } || !int.TryParse(match.Groups[1].Value, out var number)) return null;
        var index = number - 1;
        if (index < 0 || index >= normalizedTexts.Count) return null;

        var category = ReviewAspectLexicon.NormalizeCategory(ReadString(item, "category"));
        if (category is null) return null;

        var sentiment = ReadString(item, "sentiment")?.Trim().ToLowerInvariant();
        if (sentiment is null || !Sentiments.Contains(sentiment)) return null;

        if (!item.TryGetProperty("confidence", out var confidenceElement) ||
            confidenceElement.ValueKind != JsonValueKind.Number ||
            !confidenceElement.TryGetDecimal(out var confidence))
            return null;
        confidence = Math.Clamp(confidence, 0m, 1m);

        var quote = ReadString(item, "quote")?.Trim();
        if (string.IsNullOrWhiteSpace(quote) || quote.Length > MaxQuoteLength) return null;
        // Evidence must really be in the review text.
        if (!normalizedTexts[index].Contains(Normalize(quote), StringComparison.Ordinal)) return null;

        return new ReviewObservation(index, category, sentiment, confidence, quote);
    }

    private static string? ReadString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static string Normalize(string text) =>
        WhitespaceRegex().Replace(text, " ").Trim().ToLowerInvariant();

    [GeneratedRegex(@"^```(?:json)?|```$", RegexOptions.Multiline)]
    private static partial Regex FenceRegex();

    [GeneratedRegex(@"^R(\d+)$", RegexOptions.IgnoreCase)]
    private static partial Regex ReviewIdRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
