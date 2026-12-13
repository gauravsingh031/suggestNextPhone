using Moq;
using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;
using Nivora.PhoneAdvisor.Application.Services;

namespace Nivora.PhoneAdvisor.UnitTests;

public sealed class RecommendationServiceTests
{
    [Fact]
    public async Task SearchAsync_AppliesBudgetAndReturnsTopThree()
    {
        var phones = new[]
        {
            Phone("10000000-0000-0000-0000-000000000001", "A", 24999, 5000),
            Phone("10000000-0000-0000-0000-000000000002", "B", 27999, 4500),
            Phone("10000000-0000-0000-0000-000000000003", "C", 29999, 4000),
            Phone("10000000-0000-0000-0000-000000000004", "D", 31999, 5000)
        };
        var repository = new Mock<ISmartphoneRepository>();
        repository.Setup(x => x.SearchAsync(It.Is<SmartphoneSearchRequest>(r =>
            r.MinPrice == 20000 && r.MaxPrice == 30000), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResultDto<SmartphoneSummaryDto>(phones, 1, 100, 4));
        var service = new RecommendationService(repository.Object);
        var request = new RecommendationSearchRequest(20000, 30000, null, 20, 90, 40, 70, 80);

        var result = await service.SearchAsync(request, CancellationToken.None);

        Assert.Equal(3, result.Count);
        Assert.All(result, x => Assert.InRange(x.OverallScore, 0, 100));
        Assert.All(result, x => Assert.Contains(x.CategoryScores, c => c.Category == "Camera" && c.Score is null));
        Assert.True(result[0].LowestPrice <= 30000);
    }

    [Fact]
    public async Task SearchAsync_DoesNotClaimBudgetMatchWhenPriceIsOutsideBudget()
    {
        // Repository returns a phone with a price below the requested minimum (e.g. it also has a pricier listing).
        var cheap = Phone("10000000-0000-0000-0000-000000000001", "A", 15000, 5000);
        var repository = new Mock<ISmartphoneRepository>();
        repository.Setup(x => x.SearchAsync(It.IsAny<SmartphoneSearchRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResultDto<SmartphoneSummaryDto>([cheap], 1, 100, 1));
        var service = new RecommendationService(repository.Object);

        var result = await service.SearchAsync(
            new RecommendationSearchRequest(20000, 30000, null, 20, 20, 20, 20, 20), CancellationToken.None);

        Assert.DoesNotContain("within your budget.", result[0].Explanation);
        Assert.Contains("lowest listed price is INR 15000", result[0].Explanation);
    }

    [Fact]
    public async Task SearchAsync_WarnsWhenHighPriorityCategoriesCannotBeScored()
    {
        var phone = Phone("10000000-0000-0000-0000-000000000001", "A", 25000, 5000);
        var repository = new Mock<ISmartphoneRepository>();
        repository.Setup(x => x.SearchAsync(It.IsAny<SmartphoneSearchRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResultDto<SmartphoneSummaryDto>([phone], 1, 100, 1));
        var service = new RecommendationService(repository.Object);

        var result = await service.SearchAsync(
            new RecommendationSearchRequest(20000, 30000, null, 90, 85, 40, 70, 80), CancellationToken.None);

        Assert.Contains("within your budget.", result[0].Explanation);
        Assert.Contains("Not scored (no data): Camera, Software.", result[0].Explanation);
        Assert.Contains("Camera, Software are high priorities for you (50%+) but could not be evaluated", result[0].Explanation);
    }

    [Fact]
    public async Task CompareAsync_ReturnsUniqueExistingPhonesAndLimitsInput()
    {
        var first = Phone("10000000-0000-0000-0000-000000000001", "A", 24999, 5000);
        var second = Phone("10000000-0000-0000-0000-000000000002", "B", 27999, 4500);
        var repository = new Mock<ISmartphoneRepository>();
        repository.Setup(x => x.GetByIdAsync(first.Id, It.IsAny<CancellationToken>())).ReturnsAsync(first);
        repository.Setup(x => x.GetByIdAsync(second.Id, It.IsAny<CancellationToken>())).ReturnsAsync(second);
        var service = new RecommendationService(repository.Object);

        var result = await service.CompareAsync(
            new ComparisonRequest([first.Id, first.Id, second.Id]),
            CancellationToken.None);

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task SearchAsync_RejectsInvalidBudget()
    {
        var service = new RecommendationService(new Mock<ISmartphoneRepository>().Object);

        await Assert.ThrowsAsync<ArgumentException>(() => service.SearchAsync(
            new RecommendationSearchRequest(30000, 20000, null, 20, 20, 20, 20, 20),
            CancellationToken.None));
    }

    [Fact]
    public async Task CompareAsync_RejectsMoreThanThreePhones()
    {
        var service = new RecommendationService(new Mock<ISmartphoneRepository>().Object);
        var ids = Enumerable.Range(1, 4).Select(x => Guid.NewGuid()).ToList();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.CompareAsync(
            new ComparisonRequest(ids),
            CancellationToken.None));
    }

    private static SmartphoneSummaryDto Phone(
        string id,
        string model,
        decimal price,
        int battery) => new(
            Guid.Parse(id),
            "Brand",
            model,
            "Android",
            battery,
            6.5m,
            "Snapdragon 7 Gen 1",
            [new VariantDto(Guid.NewGuid(), 8, 128, null, price, new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero))],
            price,
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
}
