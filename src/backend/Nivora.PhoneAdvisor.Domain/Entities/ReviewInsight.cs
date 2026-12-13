namespace Nivora.PhoneAdvisor.Domain.Entities;

public sealed class ReviewInsight
{
    public Guid Id { get; set; }
    public Guid ReviewId { get; set; }
    public Review Review { get; set; } = null!;
    public string Category { get; set; } = string.Empty;
    public string Sentiment { get; set; } = string.Empty;
    public decimal Confidence { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string EvidenceReference { get; set; } = string.Empty;
}
