namespace Nivora.PhoneAdvisor.Domain.Entities;

public sealed class ReviewAnalysis
{
    public Guid Id { get; set; }
    public Guid SmartphoneId { get; set; }
    public Smartphone Smartphone { get; set; } = null!;
    public string Category { get; set; } = string.Empty;
    public int PositiveCount { get; set; }
    public int NegativeCount { get; set; }
    public int NeutralCount { get; set; }
    public decimal Confidence { get; set; }
    public DateTimeOffset GeneratedAt { get; set; }
}
