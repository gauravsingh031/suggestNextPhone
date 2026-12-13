using System.Text.RegularExpressions;

namespace Nivora.PhoneAdvisor.Application.Services;

/// <summary>Decides whether a video title is about a given smartphone model.</summary>
public static partial class ModelNameMatcher
{
    // Connectivity suffixes are often left out of video titles and do not identify a model.
    private static readonly HashSet<string> NonIdentifying = ["5g", "4g", "3g", "lte", "wifi"];

    public static bool TitleMatches(string model, string title)
    {
        var modelTokens = Tokenize(model).Where(t => !NonIdentifying.Contains(t)).ToList();
        if (modelTokens.Count == 0) return false;
        var titleTokens = Tokenize(title).ToHashSet(StringComparer.Ordinal);

        // Tokens with digits (e.g. "a35", "13", "8a") identify the model and must all be present.
        if (modelTokens.Where(t => t.Any(char.IsDigit)).Any(t => !titleTokens.Contains(t)))
            return false;

        var matched = modelTokens.Count(titleTokens.Contains);
        return matched >= Math.Ceiling(modelTokens.Count * 0.6);
    }

    private static List<string> Tokenize(string text) =>
        TokenRegex().Matches(text.ToLowerInvariant()).Select(m => m.Value).ToList();

    [GeneratedRegex("[a-z0-9]+")]
    private static partial Regex TokenRegex();
}
