namespace Nivora.PhoneAdvisor.Domain.Entities;

public sealed class Review
{
    public Guid Id { get; set; }
    public Guid SmartphoneId { get; set; }
    public Smartphone Smartphone { get; set; } = null!;
    public string Source { get; set; } = string.Empty;
    public string? ExternalReviewId { get; set; }
    public string SourceUrl { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public decimal? Rating { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public DateTimeOffset RetrievedAt { get; set; }
    public ICollection<ReviewInsight> Insights { get; set; } = [];
}
