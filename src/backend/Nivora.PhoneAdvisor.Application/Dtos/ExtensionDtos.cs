namespace Nivora.PhoneAdvisor.Application.Dtos;
using System.ComponentModel.DataAnnotations;

public sealed record IdentifyPhoneRequest(
    [property: Required][property: StringLength(8000, MinimumLength = 3)] string ProductText,
    string? PageUrl,
    string? DisplayedPrice);

public sealed record ExtensionPhoneDto(
    Guid SmartphoneId,
    string Brand,
    string Model,
    decimal? LowestPrice,
    decimal Confidence,
    IReadOnlyList<CategoryScoreDto> CategoryScores,
    IReadOnlyList<string> Strengths,
    IReadOnlyList<string> Weaknesses,
    IReadOnlyList<RecommendationDto> Alternatives);
