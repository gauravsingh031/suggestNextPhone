using System.Text.RegularExpressions;

namespace Nivora.PhoneAdvisor.Application.Services;

public static class ReviewAspectLexicon
{
    public static readonly IReadOnlyList<string> Categories =
    [
        "Camera", "Battery", "Gaming", "Display", "Software",
        "Heating", "Connectivity", "Build quality", "Long-term ownership"
    ];

    private static Regex R(string pattern) =>
        new(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Dictionary<string, Regex> AspectTerms = new()
    {
        ["Camera"] = R(@"\b(camera|cameras|photo|photos|photography|picture|pictures|selfie|selfies|zoom|low[- ]light|night mode|portrait|lens|video recording)\b"),
        ["Battery"] = R(@"\b(battery|backup|charging|charger|charge|mah|screen[- ]on time)\b"),
        ["Gaming"] = R(@"\b(gaming|game|games|gamer|bgmi|pubg|genshin|fps|frame rates?|performance|processor|chipset)\b"),
        ["Display"] = R(@"\b(display|screen|brightness|amoled|oled|lcd|refresh rate|panel|bezels?)\b"),
        ["Software"] = R(@"\b(software|updates?|ui|oneui|miui|hyperos|oxygenos|android|bloatware|ads|bugs?|buggy|glitch\w*)\b"),
        ["Heating"] = R(@"\b(heat|heats|heated|heating|overheat\w*|hot|warm|thermals?|cool|cooling)\b"),
        ["Connectivity"] = R(@"\b(network|signal|wi-?fi|bluetooth|5g|4g|connectivity|reception|call quality|gps)\b"),
        ["Build quality"] = R(@"\b(build|plastic|glass|metal|durab\w+|sturdy|flimsy|creak\w*|premium feel)\b"),
        ["Long-term ownership"] = R(@"\b(long[- ]term|months?|years?|since i (bought|got)|still (works|working)|daily driver)\b"),
    };

    public static IEnumerable<string> CategoriesMentionedIn(string text) =>
        AspectTerms.Where(pair => pair.Value.IsMatch(text)).Select(pair => pair.Key);

    public static bool MentionsAnyAspect(string text) => CategoriesMentionedIn(text).Any();

    public static string? NormalizeCategory(string? value) =>
        Categories.FirstOrDefault(c => string.Equals(c, value?.Trim(), StringComparison.OrdinalIgnoreCase));
}
