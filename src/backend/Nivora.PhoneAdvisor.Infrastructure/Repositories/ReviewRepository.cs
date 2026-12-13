using Microsoft.EntityFrameworkCore;
using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;
using Nivora.PhoneAdvisor.Domain.Entities;
using Nivora.PhoneAdvisor.Infrastructure.Persistence;

namespace Nivora.PhoneAdvisor.Infrastructure.Repositories;

public sealed class ReviewRepository(PhoneAdvisorDbContext dbContext) : IReviewRepository
{
    public async Task<DateTimeOffset?> GetLatestRetrievalAsync(Guid smartphoneId, CancellationToken cancellationToken) =>
        await dbContext.Reviews
            .Where(x => x.SmartphoneId == smartphoneId)
            .MaxAsync(x => (DateTimeOffset?)x.RetrievedAt, cancellationToken);

    public async Task<IReadOnlyList<ReviewDto>> GetAsync(Guid smartphoneId, int max, CancellationToken cancellationToken)
    {
        var rows = await dbContext.Reviews
            .AsNoTracking()
            .Where(x => x.SmartphoneId == smartphoneId)
            .OrderByDescending(x => x.PublishedAt)
            .ThenBy(x => x.Id)
            .Take(max)
            .ToListAsync(cancellationToken);

        return rows.Select(x => new ReviewDto(
            x.Source, x.ExternalReviewId, x.SourceUrl, x.Title, x.Content, x.Rating, x.PublishedAt, x.RetrievedAt)).ToList();
    }

    public async Task<int> AddNewAsync(
        Guid smartphoneId,
        IReadOnlyList<ReviewDto> reviews,
        CancellationToken cancellationToken)
    {
        var existing = await dbContext.Reviews
            .Where(x => x.SmartphoneId == smartphoneId && x.ExternalReviewId != null)
            .Select(x => x.Source + "|" + x.ExternalReviewId)
            .ToListAsync(cancellationToken);
        var known = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);

        var added = 0;
        foreach (var review in reviews)
        {
            if (review.ExternalReviewId is null || !known.Add($"{review.Source}|{review.ExternalReviewId}"))
                continue; // duplicates are skipped; reviews without a stable id are not stored

            dbContext.Reviews.Add(new Review
            {
                Id = Guid.NewGuid(),
                SmartphoneId = smartphoneId,
                Source = review.Source,
                ExternalReviewId = review.ExternalReviewId,
                SourceUrl = review.SourceUrl,
                Title = review.Title,
                Content = review.Content,
                Rating = review.Rating,
                PublishedAt = review.PublishedAt,
                RetrievedAt = review.RetrievedAt
            });
            added++;
        }

        if (added > 0) await dbContext.SaveChangesAsync(cancellationToken);
        return added;
    }

    public async Task SaveAnalysisAsync(
        Guid smartphoneId,
        IReadOnlyList<ReviewCategoryResult> categories,
        DateTimeOffset generatedAt,
        CancellationToken cancellationToken)
    {
        var old = await dbContext.ReviewAnalyses
            .Where(x => x.SmartphoneId == smartphoneId)
            .ToListAsync(cancellationToken);
        dbContext.ReviewAnalyses.RemoveRange(old);

        dbContext.ReviewAnalyses.AddRange(categories.Select(c => new ReviewAnalysis
        {
            Id = Guid.NewGuid(),
            SmartphoneId = smartphoneId,
            Category = c.Category,
            PositiveCount = c.PositiveCount,
            NegativeCount = c.NegativeCount,
            NeutralCount = c.NeutralCount,
            Confidence = c.Confidence,
            GeneratedAt = generatedAt
        }));
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
