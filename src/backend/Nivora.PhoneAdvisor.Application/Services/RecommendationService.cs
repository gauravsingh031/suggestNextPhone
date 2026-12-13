using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;

namespace Nivora.PhoneAdvisor.Application.Services;

public sealed class RecommendationService(ISmartphoneRepository repository) : IRecommendationService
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
                .Select(x => $"{x.Category} evidence scores well").Take(3).ToList();
            var weaknesses = categoryScores.Where(x => x.Score is < 60)
                .Select(x => $"{x.Category} evidence is limited or weaker").Take(3).ToList();
            var budgetText = phone.LowestPrice.HasValue
                ? $"matches the requested budget at INR {phone.LowestPrice:0}"
                : "has no verified price";
            var explanation = $"{phone.Brand} {phone.Model} {budgetText}. Ranking uses available specifications only; " +
                              "missing camera, software, and review evidence is clearly identified.";

            return new RecommendationDto(
                phone.Id, phone.Brand, phone.Model, phone.LowestPrice,
                Math.Round(overall, 1), confidence, categoryScores, strengths, weaknesses,
                explanation, phone.PriceVerifiedAt);
        })
        .OrderByDescending(x => x.OverallScore)
        .ThenBy(x => x.LowestPrice)
        .Take(3)
        .ToList();

        return ranked;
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
