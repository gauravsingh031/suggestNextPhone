using System.Text.Json;
using Microsoft.Extensions.Logging;
using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Application.Services;

public sealed class RecommendationService(
    ISmartphoneRepository repository,
    IRecommendationHistoryRepository? history = null,
    ILogger<RecommendationService>? logger = null) : IRecommendationService
{
    public async Task<IReadOnlyList<RecommendationDto>> SearchAsync(
        RecommendationSearchRequest request,
        CancellationToken cancellationToken)
    {
        if (request.MinBudget is < 0) throw new ArgumentOutOfRangeException(nameof(request.MinBudget));
        if (request.MaxBudget is < 0) throw new ArgumentOutOfRangeException(nameof(request.MaxBudget));
        if (request.MinBudget.HasValue && request.MaxBudget.HasValue &&
            request.MinBudget.Value > request.MaxBudget.Value)
            throw new ArgumentException("Minimum budget cannot exceed maximum budget.");

        var priorities = new[]
        {
            request.CameraWeight,
            request.BatteryWeight,
            request.GamingWeight,
            request.DisplayWeight,
            request.SoftwareWeight
        };
        if (priorities.Any(x => x is < 0 or > 100))
            throw new ArgumentOutOfRangeException(nameof(request.CameraWeight), "Priority values must be from 0 to 100.");

        if (priorities.Sum() == 0)
            priorities = [20, 20, 20, 20, 20];

        var normalized = priorities.Select(x => x / (decimal)priorities.Sum()).ToArray();
        var searchRequest = new SmartphoneSearchRequest(
            null, null, request.MinBudget, request.MaxBudget, null, null,
            null, null, null, 1, 100, "price", request.Brands);
        var search = await repository.SearchAsync(searchRequest, cancellationToken);

        var ranked = search.Items.Select(phone =>
        {
            var battery = phone.BatteryCapacityMah.HasValue ? ScoreBattery(phone.BatteryCapacityMah.Value) : (decimal?)null;
            var display = phone.DisplaySizeInches.HasValue ? ScoreDisplay(phone.DisplaySizeInches.Value) : (decimal?)null;
            var gaming = phone.Processor is null ? (decimal?)null : ScoreProcessor(phone.Processor);
            var categoryScores = new[]
            {
                new CategoryScoreDto("Camera", null, "Insufficient specification evidence"),
                new CategoryScoreDto("Battery", battery, battery.HasValue ? "Specification-based estimate" : "Not available"),
                new CategoryScoreDto("Gaming", gaming, gaming.HasValue ? "Processor-based estimate" : "Not available"),
                new CategoryScoreDto("Display", display, display.HasValue ? "Specification-based estimate" : "Not available"),
                new CategoryScoreDto("Software", null, "Insufficient specification evidence")
            };

            var available = categoryScores
                .Select((category, index) => (category.Score, weight: normalized[index]))
                .Where(x => x.Score.HasValue)
                .ToList();
            var availableWeight = available.Sum(x => x.weight);
            var overall = availableWeight == 0
                ? 0
                : available.Sum(x => x.Score!.Value * x.weight) / availableWeight;
            var confidence = availableWeight == 0 ? 0.1m : Math.Round(Math.Min(0.95m, 0.35m + availableWeight * 0.6m), 2);

            var strengths = categoryScores.Where(x => x.Score >= 75)
                .Select(x => $"{x.Category}: {x.EvidenceStatus.ToLowerInvariant()} scores well").Take(3).ToList();
            var weaknesses = categoryScores.Where(x => x.Score is < 60)
                .Select(x => $"{x.Category}: {x.EvidenceStatus.ToLowerInvariant()} scores low").Take(3).ToList();
            var explanation = BuildExplanation(phone, request, categoryScores, priorities);

            return new RecommendationDto(
                phone.Id, phone.Brand, phone.Model, phone.LowestPrice,
                Math.Round(overall, 1), confidence, categoryScores, strengths, weaknesses,
                explanation, phone.PriceVerifiedAt);
        })
        .OrderByDescending(x => x.OverallScore)
        .ThenBy(x => x.LowestPrice)
        .Take(3)
        .ToList();

        await RecordHistoryAsync(request, ranked, cancellationToken);
        return ranked;
    }

    /// <summary>
    /// Stores the search criteria and the recommended phone ids. Only the preference values are kept —
    /// no user identifiers — and a storage failure never breaks the recommendation itself.
    /// </summary>
    private async Task RecordHistoryAsync(
        RecommendationSearchRequest request,
        IReadOnlyList<RecommendationDto> ranked,
        CancellationToken cancellationToken)
    {
        if (history is null) return;
        try
        {
            await history.AddAsync(
                JsonSerializer.Serialize(request),
                JsonSerializer.Serialize(ranked.Select(x => x.SmartphoneId)),
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger?.LogWarning(exception, "Could not record recommendation history.");
        }
    }

    private static string BuildExplanation(
        SmartphoneSummaryDto phone,
        RecommendationSearchRequest request,
        IReadOnlyList<CategoryScoreDto> categories,
        int[] priorities)
    {
        var parts = new List<string>();
        var name = $"{phone.Brand} {phone.Model}";

        // Budget: only claim a match when the verified price is actually inside the range.
        var hasBudget = request.MinBudget.HasValue || request.MaxBudget.HasValue;
        if (!phone.LowestPrice.HasValue)
            parts.Add($"{name} has no verified price on record, so the budget could not be checked.");
        else if (!hasBudget)
            parts.Add($"{name} is listed at INR {phone.LowestPrice:0} (no budget was specified).");
        else if ((request.MinBudget is null || phone.LowestPrice >= request.MinBudget) &&
                 (request.MaxBudget is null || phone.LowestPrice <= request.MaxBudget))
            parts.Add($"{name} is listed at INR {phone.LowestPrice:0}, within your budget.");
        else
            parts.Add($"{name} has a price within your budget, but its lowest listed price is INR {phone.LowestPrice:0}.");

        if (phone.PriceVerifiedAt.HasValue)
            parts.Add($"Price last checked {phone.PriceVerifiedAt:yyyy-MM-dd}; current availability is not verified.");

        var scored = categories.Where(x => x.Score.HasValue).Select(x => x.Category).ToList();
        if (scored.Count > 0)
            parts.Add($"Scored from advertised specifications only ({string.Join(", ", scored)}); no review evidence was used.");

        var unscored = categories.Where(x => !x.Score.HasValue).Select(x => x.Category).ToList();
        if (unscored.Count > 0)
            parts.Add($"Not scored (no data): {string.Join(", ", unscored)}.");

        var importantUnscored = categories
            .Select((category, index) => (category, priority: priorities[index]))
            .Where(x => !x.category.Score.HasValue && x.priority >= 50)
            .Select(x => x.category.Category)
            .ToList();
        if (importantUnscored.Count > 0)
            parts.Add($"Warning: {string.Join(", ", importantUnscored)} are high priorities for you (50%+) but could not be evaluated, so this ranking is incomplete.");

        return string.Join(" ", parts);
    }

    public async Task<IReadOnlyList<SmartphoneSummaryDto>> CompareAsync(
        ComparisonRequest request,
        CancellationToken cancellationToken)
    {
        if (request.SmartphoneIds.Count is < 1 or > 3)
            throw new ArgumentOutOfRangeException(nameof(request.SmartphoneIds), "Choose between 1 and 3 smartphones.");

        var phones = new List<SmartphoneSummaryDto>();
        foreach (var id in request.SmartphoneIds.Distinct())
        {
            var phone = await repository.GetByIdAsync(id, cancellationToken);
            if (phone is not null) phones.Add(phone);
        }
        return phones;
    }

    private static decimal ScoreBattery(int capacity) => capacity switch
    {
        >= 5000 => 90,
        >= 4500 => 78,
        >= 4000 => 68,
        _ => 55
    };

    private static decimal ScoreDisplay(decimal inches) =>
        inches >= 6.5m ? 82 : inches >= 6.1m ? 76 : 68;

    private static decimal ScoreProcessor(string processor)
    {
        var value = processor.ToLowerInvariant();
        if (value.Contains("8 gen") || value.Contains("tensor g3") ||
            value.Contains("dimensity 7200") || value.Contains("snapdragon 7") ||
            value.Contains("exynos 1380"))
            return 72;
        return 65;
    }
}
