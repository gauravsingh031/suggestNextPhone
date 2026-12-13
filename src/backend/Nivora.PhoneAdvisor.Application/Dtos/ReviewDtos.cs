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

public sealed record ReviewCategoryResult(
    string Category,
    int PositiveCount,
    int NegativeCount,
    int NeutralCount,
    decimal Confidence,
    IReadOnlyList<string> SupportingEvidence,
    string Summary);

public sealed record ReviewAnalysisResult(
    string AnalysisMode,
    IReadOnlyList<ReviewCategoryResult> Categories,
    IReadOnlyList<ReviewDto> Reviews);

public sealed record ReviewSearchRequest(
    [property: StringLength(200)] string? SmartphoneModel,
    Guid? SmartphoneId);
