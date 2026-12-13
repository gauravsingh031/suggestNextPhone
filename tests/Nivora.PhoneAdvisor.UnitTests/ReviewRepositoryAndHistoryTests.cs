using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;
using Nivora.PhoneAdvisor.Application.Services;
using Nivora.PhoneAdvisor.Domain.Entities;
using Nivora.PhoneAdvisor.Infrastructure.Persistence;
using Nivora.PhoneAdvisor.Infrastructure.Repositories;
using static Nivora.PhoneAdvisor.UnitTests.TestSupport;

namespace Nivora.PhoneAdvisor.UnitTests;

public sealed class ReviewRepositoryAndHistoryTests
{
    private static PhoneAdvisorDbContext Db() =>
        new(new DbContextOptionsBuilder<PhoneAdvisorDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static async Task<Guid> AddPhone(PhoneAdvisorDbContext db)
    {
        var brand = new Brand { Id = Guid.NewGuid(), Name = "B" };
        var phone = new Smartphone { Id = Guid.NewGuid(), Brand = brand, BrandId = brand.Id, Model = "M", OperatingSystem = "Android" };
        db.Smartphones.Add(phone);
        await db.SaveChangesAsync();
        return phone.Id;
    }

    [Fact]
    public async Task AddNewSkipsReviewsAlreadyStoredAndThoseWithoutStableId()
    {
        using var db = Db();
        var id = await AddPhone(db);
        var repo = new ReviewRepository(db);

        var first = await repo.AddNewAsync(id, [Review("a", "one"), Review("b", "two"), Review("a", "one again")], CancellationToken.None);
        var second = await repo.AddNewAsync(id, [Review("a", "one"), Review("c", "three"), Review("d", "x") with { ExternalReviewId = null }], CancellationToken.None);

        Assert.Equal(2, first);
        Assert.Equal(1, second);
        Assert.Equal(3, (await repo.GetAsync(id, 100, CancellationToken.None)).Count);
        Assert.NotNull(await repo.GetLatestRetrievalAsync(id, CancellationToken.None));
    }

    [Fact]
    public async Task SaveAnalysisReplacesPreviousAggregates()
    {
        using var db = Db();
        var id = await AddPhone(db);
        var repo = new ReviewRepository(db);
        var now = DateTimeOffset.UtcNow;

        await repo.SaveAnalysisAsync(id, [new ReviewCategoryResult("Battery", 1, 0, 0, 0.5m, [], "s")], now, CancellationToken.None);
        await repo.SaveAnalysisAsync(id, [new ReviewCategoryResult("Battery", 3, 1, 0, 0.7m, [], "s"), new ReviewCategoryResult("Camera", 0, 0, 0, 0m, [], "s")], now, CancellationToken.None);

        var rows = await db.ReviewAnalyses.ToListAsync();
        Assert.Equal(2, rows.Count);
        Assert.Equal(3, rows.Single(r => r.Category == "Battery").PositiveCount);
    }

    [Fact]
    public async Task RecommendationSearchRecordsCriteriaAndTopIds()
    {
        var phone = new SmartphoneSummaryDto(Guid.NewGuid(), "B", "M", "Android", 5000, 6.5m, "Snapdragon 7 Gen 1", [], 25000, null);
        var repository = new Mock<ISmartphoneRepository>();
        repository.Setup(x => x.SearchAsync(It.IsAny<SmartphoneSearchRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResultDto<SmartphoneSummaryDto>([phone], 1, 100, 1));
        var history = new Mock<IRecommendationHistoryRepository>();
        string? criteria = null, ids = null;
        history.Setup(x => x.AddAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, CancellationToken>((c, i, _) => { criteria = c; ids = i; })
            .Returns(Task.CompletedTask);

        await new RecommendationService(repository.Object, history.Object)
            .SearchAsync(new RecommendationSearchRequest(20000, 30000, null, 90, 85, 40, 70, 80), CancellationToken.None);

        Assert.Contains("\"MaxBudget\":30000", criteria);
        Assert.Contains(phone.Id.ToString(), ids);
    }

    [Fact]
    public async Task HistoryFailureDoesNotBreakRecommendations()
    {
        var phone = new SmartphoneSummaryDto(Guid.NewGuid(), "B", "M", "Android", 5000, 6.5m, null, [], 25000, null);
        var repository = new Mock<ISmartphoneRepository>();
        repository.Setup(x => x.SearchAsync(It.IsAny<SmartphoneSearchRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResultDto<SmartphoneSummaryDto>([phone], 1, 100, 1));
        var history = new Mock<IRecommendationHistoryRepository>();
        history.Setup(x => x.AddAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("db down"));

        var result = await new RecommendationService(repository.Object, history.Object, NullLogger<RecommendationService>.Instance)
            .SearchAsync(new RecommendationSearchRequest(null, null, null, 20, 20, 20, 20, 20), CancellationToken.None);

        Assert.Single(result);
    }
}
