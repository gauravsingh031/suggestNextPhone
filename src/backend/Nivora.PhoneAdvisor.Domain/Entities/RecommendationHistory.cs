namespace Nivora.PhoneAdvisor.Domain.Entities;

/// <summary>A past recommendation search. Holds preference values only; never user identifiers.</summary>
public sealed class RecommendationHistory
{
    public Guid Id { get; set; }
    /// <summary>JSON of the search criteria (budget, brands, priorities).</summary>
    public string SearchCriteria { get; set; } = "{}";
    /// <summary>JSON array of the recommended smartphone ids, best first.</summary>
    public string RecommendedSmartphones { get; set; } = "[]";
    public DateTimeOffset CreatedAt { get; set; }
}
