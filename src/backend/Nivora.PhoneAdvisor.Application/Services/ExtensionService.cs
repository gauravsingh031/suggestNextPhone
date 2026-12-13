using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Application.Services;

public sealed class ExtensionService(
    ISmartphoneRepository smartphoneRepository,
    IRecommendationService recommendationService) : IExtensionService
{
    public async Task<ExtensionPhoneDto?> IdentifyAsync(
        IdentifyPhoneRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.ProductText))
            throw new ArgumentException("Product text is required.");
        if (request.ProductText.Length > 8000)
            throw new ArgumentException("Product text exceeds the allowed 8000 characters.");

        var withoutBrand = Brand.Replace(request.ProductText.Trim(), string.Empty, 1);
        var candidates = new List<string>();
        foreach (var source in new[] { withoutBrand, request.ProductText })
        {
            var words = CleanTitle(source).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            // Longest first; fall back to shorter prefixes (listings append marketing text after the model).
            for (var count = Math.Min(words.Length, 6); count >= 2; count--)
                candidates.Add(string.Join(' ', words.Take(count)));
        }

        SmartphoneSummaryDto? phone = null;
        foreach (var candidate in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var search = await smartphoneRepository.SearchAsync(
                new SmartphoneSearchRequest(
                    candidate,
                    null, null, null, null, null, null, null, null,
                    1, 2, "price"),
                cancellationToken);
            // Only accept an unambiguous match; guessing between several phones would be wrong.
            if (search.Items.Count == 1)
            {
                phone = search.Items[0];
                break;
            }
        }
        if (phone is null) return null;
        return await GetRecommendationAsync(phone.Id, cancellationToken);
    }

    private static readonly System.Text.RegularExpressions.Regex Brand = new(
        @"^\s*(Samsung|Xiaomi|Google|OnePlus)\s+",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

    private static readonly System.Text.RegularExpressions.Regex Bracketed = new(
        @"[\(\[][^\)\]]*[\)\]]", System.Text.RegularExpressions.RegexOptions.Compiled);

    private static readonly System.Text.RegularExpressions.Regex Memory = new(
        @"\b\d+\s*(gb|tb)\b|\b(ram|rom|storage)\b",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>Drops bracketed text, memory/storage variants and separators, keeping the model words.</summary>
    private static string CleanTitle(string text)
    {
        var cleaned = Bracketed.Replace(text, " ");
        cleaned = Memory.Replace(cleaned, " ");
        cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"[,;|/–—-]+", " ");
        return System.Text.RegularExpressions.Regex.Replace(cleaned, @"\s+", " ").Trim();
    }

    public async Task<ExtensionPhoneDto?> GetRecommendationAsync(
        Guid smartphoneId,
        CancellationToken cancellationToken)
    {
        var phone = await smartphoneRepository.GetByIdAsync(smartphoneId, cancellationToken);
        if (phone is null) return null;

        var recommendations = await recommendationService.SearchAsync(
            new RecommendationSearchRequest(
                null,
                phone.LowestPrice is null ? null : phone.LowestPrice * 1.25m,
                null,
                20, 20, 20, 20, 20),
            cancellationToken);

        var current = recommendations.FirstOrDefault(x => x.SmartphoneId == smartphoneId);
        var alternatives = recommendations
            .Where(x => x.SmartphoneId != smartphoneId)
            .Take(3)
            .ToList();

        var categoryScores = current?.CategoryScores ??
            [
                new CategoryScoreDto("Camera", null, "Insufficient review evidence"),
                new CategoryScoreDto("Battery", null, "Insufficient review evidence"),
                new CategoryScoreDto("Gaming", null, "Insufficient review evidence"),
                new CategoryScoreDto("Display", null, "Insufficient review evidence"),
                new CategoryScoreDto("Software", null, "Insufficient review evidence")
            ];

        return new ExtensionPhoneDto(
            phone.Id,
            phone.Brand,
            phone.Model,
            phone.LowestPrice,
            current?.Confidence ?? 0.1m,
            categoryScores,
            current?.Strengths ?? [],
            current?.Weaknesses ?? [],
            alternatives);
    }
}
