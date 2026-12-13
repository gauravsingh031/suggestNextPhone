namespace Nivora.PhoneAdvisor.Application.Dtos;
using System.ComponentModel.DataAnnotations;

public sealed record ReviewDto(
    string Source,
    string? ExternalReviewId,
    string SourceUrl,
    string Title,
    string Content,
    decimal? Rating,
    DateTimeOffset? PublishedAt,
    DateTimeOffset RetrievedAt);

/// <summary>A quote from a retrieved review that supports a category observation.</summary>
public sealed record EvidenceDto(string Source, string SourceUrl, string Sentiment, string Quote);

public sealed record ReviewCategoryResult(
    string Category,
    int PositiveCount,
    int NegativeCount,
    int NeutralCount,
    decimal Confidence,
    IReadOnlyList<string> SupportingEvidence,
    string Summary,
    IReadOnlyList<EvidenceDto>? EvidenceItems = null);

public sealed record ReviewAnalysisResult(
    string AnalysisMode,
    IReadOnlyList<ReviewCategoryResult> Categories,
    IReadOnlyList<ReviewDto> Reviews,
    bool IsBasicAnalysis = false,
    string ProviderStatus = "Available",
    string? ProviderMessage = null,
    bool FromCache = false,
    DateTimeOffset? ReviewsRetrievedAt = null);

public enum ReviewProviderStatus
{
    Available,
    NotConfigured,
    QuotaExceeded,
    Unavailable
}

/// <summary>Reviews returned by a provider plus an explicit status, so failures are never silent.</summary>
public sealed record ReviewSearchOutcome(
    IReadOnlyList<ReviewDto> Reviews,
    ReviewProviderStatus Status,
    string? Message = null);

public sealed record ReviewSearchRequest(
    [property: StringLength(200)] string? SmartphoneModel,
    Guid? SmartphoneId);
