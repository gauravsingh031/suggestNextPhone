using Microsoft.Extensions.Caching.Memory;
using Moq;
using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;
using Nivora.PhoneAdvisor.Application.Services;
using static Nivora.PhoneAdvisor.UnitTests.TestSupport;

namespace Nivora.PhoneAdvisor.UnitTests;

public sealed class ReviewServiceTests
{
    private static readonly Guid PhoneId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private readonly Mock<IReviewProvider> _provider = new();
    private readonly Mock<ISmartphoneRepository> _phones = new();
    private readonly Mock<IReviewRepository> _reviews = new();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly List<ReviewDto> _stored = [];

    public ReviewServiceTests()
    {
        _phones.Setup(x => x.GetByIdAsync(PhoneId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SmartphoneSummaryDto(PhoneId, "Samsung", "Galaxy A35 5G", "Android", 5000, 6.6m, null, [], 27999, null));
        _reviews.Setup(x => x.GetAsync(PhoneId, It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _stored.ToList());
        _reviews.Setup(x => x.AddNewAsync(PhoneId, It.IsAny<IReadOnlyList<ReviewDto>>(), It.IsAny<CancellationToken>()))
            .Callback<Guid, IReadOnlyList<ReviewDto>, CancellationToken>((_, r, _) => _stored.AddRange(r))
            .ReturnsAsync(1);
    }

    private ReviewService Service() =>
        new(_provider.Object, new RuleBasedAnalysisProvider(), _phones.Object, _reviews.Object, _cache);

    [Fact]
    public async Task FirstRequestFetchesAndStores_SecondUsesStoredReviewsWithoutCallingProvider()
    {
        _provider.Setup(x => x.SearchAsync("Samsung Galaxy A35 5G", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReviewSearchOutcome([Review("c1", "Battery life is excellent.")], ReviewProviderStatus.Available));
        var service = Service();
        var request = new ReviewSearchRequest(null, PhoneId);

        var first = await service.SearchAsync(request, CancellationToken.None);
        var second = await service.SearchAsync(request, CancellationToken.None);

        _provider.Verify(x => x.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        _reviews.Verify(x => x.AddNewAsync(PhoneId, It.IsAny<IReadOnlyList<ReviewDto>>(), It.IsAny<CancellationToken>()), Times.Once);
        _reviews.Verify(x => x.SaveAnalysisAsync(PhoneId, It.IsAny<IReadOnlyList<ReviewCategoryResult>>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        Assert.False(first.FromCache);
        Assert.True(second.FromCache);
        Assert.Equal(1, second.Categories.Single(c => c.Category == "Battery").PositiveCount);
    }

    [Fact]
    public async Task EmptySuccessfulFetchIsRememberedSoQuotaIsNotSpentAgain()
    {
        _provider.Setup(x => x.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReviewSearchOutcome([], ReviewProviderStatus.Available));
        var service = Service();

        await service.SearchAsync(new ReviewSearchRequest(null, PhoneId), CancellationToken.None);
        var second = await service.SearchAsync(new ReviewSearchRequest(null, PhoneId), CancellationToken.None);

        _provider.Verify(x => x.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Empty(second.Reviews);
        Assert.Equal("No matching reviews were found.", second.ProviderMessage);
    }

    [Fact]
    public async Task UnconfiguredProviderIsReportedAndNothingIsFabricated()
    {
        _provider.Setup(x => x.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReviewSearchOutcome([], ReviewProviderStatus.NotConfigured, "YouTube is not configured."));

        var result = await Service().SearchAsync(new ReviewSearchRequest(null, PhoneId), CancellationToken.None);

        Assert.Equal("NotConfigured", result.ProviderStatus);
        Assert.Equal("YouTube is not configured.", result.ProviderMessage);
        Assert.Empty(result.Reviews);
        Assert.All(result.Categories, c => Assert.Equal("Insufficient review evidence", c.Summary));
        _reviews.Verify(x => x.SaveAnalysisAsync(It.IsAny<Guid>(), It.IsAny<IReadOnlyList<ReviewCategoryResult>>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task QuotaExhaustionFallsBackToStoredReviews()
    {
        _stored.Add(Review("old", "Display is bright and sharp."));
        _provider.Setup(x => x.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReviewSearchOutcome([], ReviewProviderStatus.QuotaExceeded, "quota"));

        var result = await Service().SearchAsync(new ReviewSearchRequest(null, PhoneId), CancellationToken.None);

        Assert.Equal("QuotaExceeded", result.ProviderStatus);
        Assert.Equal(1, result.Categories.Single(c => c.Category == "Display").PositiveCount);
    }

    [Fact]
    public async Task AmbiguousModelNameIsNotAttachedToAKnownPhone()
    {
        var phone = new SmartphoneSummaryDto(Guid.NewGuid(), "Samsung", "Galaxy A35", "Android", null, null, null, [], null, null);
        _phones.Setup(x => x.SearchAsync(It.IsAny<SmartphoneSearchRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResultDto<SmartphoneSummaryDto>([phone, phone], 1, 2, 2));
        _provider.Setup(x => x.SearchAsync("Galaxy", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReviewSearchOutcome([], ReviewProviderStatus.Available));

        var result = await Service().SearchAsync(new ReviewSearchRequest("Galaxy", null), CancellationToken.None);

        _reviews.Verify(x => x.AddNewAsync(It.IsAny<Guid>(), It.IsAny<IReadOnlyList<ReviewDto>>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Contains("not in the catalogue", result.ProviderMessage);
    }

    [Fact]
    public async Task UnknownSmartphoneIdThrowsNotFound() =>
        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            Service().SearchAsync(new ReviewSearchRequest(null, Guid.NewGuid()), CancellationToken.None));
}
