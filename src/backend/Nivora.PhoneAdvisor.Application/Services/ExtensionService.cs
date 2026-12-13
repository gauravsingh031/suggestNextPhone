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

        var normalized = System.Text.RegularExpressions.Regex.Replace(
            request.ProductText.Trim(),
            @"(?i)\b\d+\s*(gb|ram|storage|rom)\b",
            " ");
        normalized = System.Text.RegularExpressions.Regex.Replace(normalized, @"\s+", " ").Trim();
        var modelText = System.Text.RegularExpressions.Regex.Replace(
            normalized,
            @"(?i)^(Samsung|Xiaomi|Redmi|Google|Pixel|OnePlus)\s+",
            "");

        SmartphoneSummaryDto? phone = null;
        var candidates = new[]
        {
            modelText,
            normalized,
            modelText.Split(' ').Take(4).Aggregate((left, right) => $"{left} {right}")
        }.Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var candidate in candidates)
        {
            var search = await smartphoneRepository.SearchAsync(
                new SmartphoneSearchRequest(
                    candidate,
                    null, null, null, null, null, null, null, null,
                    1, 10, "price"),
                cancellationToken);
            phone = search.Items.FirstOrDefault();
            if (phone is not null) break;
        }
        if (phone is null) return null;
        return await GetRecommendationAsync(phone.Id, cancellationToken);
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
