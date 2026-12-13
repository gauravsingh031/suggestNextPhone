using Moq;
using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;
using Nivora.PhoneAdvisor.Application.Services;

namespace Nivora.PhoneAdvisor.UnitTests;

public sealed class ExtensionServiceTests
{
    private static readonly SmartphoneSummaryDto A35 = Phone("Samsung", "Galaxy A35 5G");
    private static readonly SmartphoneSummaryDto A55 = Phone("Samsung", "Galaxy A55 5G");
    private static readonly SmartphoneSummaryDto Pixel = Phone("Google", "Pixel 8a");

    private static SmartphoneSummaryDto Phone(string brand, string model) =>
        new(Guid.NewGuid(), brand, model, "Android", 5000, 6.5m, null, [], 25000, null);

    private static ExtensionService Service()
    {
        var catalogue = new[] { A35, A55, Pixel };
        var repository = new Mock<ISmartphoneRepository>();
        // Emulates the repository's case-insensitive partial model match.
        repository.Setup(x => x.SearchAsync(It.IsAny<SmartphoneSearchRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SmartphoneSearchRequest r, CancellationToken _) =>
            {
                var items = catalogue.Where(p => p.Model.Contains(r.Model!, StringComparison.OrdinalIgnoreCase)).ToList();
                return new PagedResultDto<SmartphoneSummaryDto>(items, 1, 2, items.Count);
            });
        foreach (var phone in catalogue)
            repository.Setup(x => x.GetByIdAsync(phone.Id, It.IsAny<CancellationToken>())).ReturnsAsync(phone);
        var recommendations = new Mock<IRecommendationService>();
        recommendations.Setup(x => x.SearchAsync(It.IsAny<RecommendationSearchRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        return new ExtensionService(repository.Object, recommendations.Object);
    }

    [Theory]
    [InlineData("Samsung Galaxy A35 5G (8GB RAM, 128GB Storage) - Awesome Navy")]
    [InlineData("Samsung Galaxy A35 5G 8GB RAM 128GB | AMOLED Display | 50MP Camera")]
    [InlineData("SAMSUNG Galaxy A35 5G [Awesome Iceblue, 8GB, 256GB]")]
    [InlineData("Galaxy A35 5G")]
    public async Task IdentifiesPhoneFromRealisticListingTitles(string title)
    {
        var result = await Service().IdentifyAsync(new IdentifyPhoneRequest(title, null, null), CancellationToken.None);
        Assert.Equal(A35.Id, result!.SmartphoneId);
    }

    [Fact]
    public async Task IdentifiesPhonesWhoseModelNameStartsWithTheProductLine()
    {
        var result = await Service().IdentifyAsync(new IdentifyPhoneRequest("Google Pixel 8a (8GB RAM, 128GB)", null, null), CancellationToken.None);
        Assert.Equal(Pixel.Id, result!.SmartphoneId);
    }

    [Fact]
    public async Task AmbiguousOrUnknownListingsAreNotGuessed()
    {
        Assert.Null(await Service().IdentifyAsync(new IdentifyPhoneRequest("Samsung Galaxy", null, null), CancellationToken.None));
        Assert.Null(await Service().IdentifyAsync(new IdentifyPhoneRequest("Nokia 3310 Classic", null, null), CancellationToken.None));
    }
}
