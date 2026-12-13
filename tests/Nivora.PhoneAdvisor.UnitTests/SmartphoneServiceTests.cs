using Moq;
using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;
using Nivora.PhoneAdvisor.Application.Services;

namespace Nivora.PhoneAdvisor.UnitTests;

public sealed class SmartphoneServiceTests
{
    [Fact]
    public async Task SearchAsync_DelegatesValidRequestToRepository()
    {
        var repository = new Mock<ISmartphoneRepository>();
        var expected = new PagedResultDto<SmartphoneSummaryDto>([], 1, 20, 0);
        var request = new SmartphoneSearchRequest(null, null, 20000, 30000, null, null, null, null, null);
        repository.Setup(x => x.SearchAsync(request, It.IsAny<CancellationToken>())).ReturnsAsync(expected);
        var service = new SmartphoneService(repository.Object);

        var result = await service.SearchAsync(request, CancellationToken.None);

        Assert.Same(expected, result);
        repository.Verify(x => x.SearchAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(-1, 30000)]
    [InlineData(40000, 30000)]
    public void SearchAsync_RejectsInvalidBudget(decimal minPrice, decimal maxPrice)
    {
        var repository = new Mock<ISmartphoneRepository>();
        var service = new SmartphoneService(repository.Object);
        var request = new SmartphoneSearchRequest(null, null, minPrice, maxPrice, null, null, null, null, null);

        Assert.ThrowsAny<ArgumentException>(() => service.SearchAsync(request, CancellationToken.None).GetAwaiter().GetResult());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void SearchAsync_RejectsInvalidPageSize(int pageSize)
    {
        var repository = new Mock<ISmartphoneRepository>();
        var service = new SmartphoneService(repository.Object);
        var request = new SmartphoneSearchRequest(null, null, null, null, null, null, null, null, null, 1, pageSize);

        Assert.Throws<ArgumentOutOfRangeException>(() => service.SearchAsync(request, CancellationToken.None).GetAwaiter().GetResult());
    }
}
