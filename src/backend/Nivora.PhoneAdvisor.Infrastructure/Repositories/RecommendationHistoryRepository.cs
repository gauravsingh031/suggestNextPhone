using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Domain.Entities;
using Nivora.PhoneAdvisor.Infrastructure.Persistence;

namespace Nivora.PhoneAdvisor.Infrastructure.Repositories;

public sealed class RecommendationHistoryRepository(PhoneAdvisorDbContext dbContext) : IRecommendationHistoryRepository
{
    public async Task AddAsync(string searchCriteriaJson, string recommendedSmartphonesJson, CancellationToken cancellationToken)
    {
        dbContext.RecommendationHistories.Add(new RecommendationHistory
        {
            Id = Guid.NewGuid(),
            SearchCriteria = searchCriteriaJson,
            RecommendedSmartphones = recommendedSmartphonesJson,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
