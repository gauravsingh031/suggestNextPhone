using System.Net;
using System.Text.RegularExpressions;

namespace Nivora.PhoneAdvisor.Application.Services;

/// <summary>
/// Cleans externally retrieved text before storage: removes markup and control characters
/// (stored-XSS / prompt-markup hygiene) and bounds its length. Content is still treated as untrusted.
/// </summary>
public static partial class ReviewTextSanitizer
{
    public static string Clean(string? text, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var decoded = WebUtility.HtmlDecode(text);
        decoded = TagRegex().Replace(decoded, " ");
        decoded = decoded.Replace('<', ' ').Replace('>', ' ');
        decoded = ControlRegex().Replace(decoded, " ");
        decoded = WhitespaceRegex().Replace(decoded, " ").Trim();
        return decoded.Length <= maxLength ? decoded : decoded[..maxLength].TrimEnd();
    }

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex TagRegex();

    [GeneratedRegex(@"[\p{Cc}\p{Cf}]")]
    private static partial Regex ControlRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
