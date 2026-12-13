namespace Nivora.PhoneAdvisor.Application.Dtos;
using System.ComponentModel.DataAnnotations;

public sealed record SmartphoneSummaryDto(
    Guid Id,
    string Brand,
    string Model,
    string OperatingSystem,
    int? BatteryCapacityMah,
    decimal? DisplaySizeInches,
    string? Processor,
    IReadOnlyList<VariantDto> Variants,
    decimal? LowestPrice,
    DateTimeOffset? PriceVerifiedAt);

public sealed record VariantDto(
    Guid Id,
    int RAMGb,
    int StorageGb,
    string? Color,
    decimal? Price,
    DateTimeOffset? PriceVerifiedAt);

public sealed record SmartphoneSearchRequest(
    string? Model,
    Guid? BrandId,
    decimal? MinPrice,
    decimal? MaxPrice,
    int? RAMGb,
    int? StorageGb,
    string? Processor,
    string? OperatingSystem,
    int? ReleaseYear,
    int Page = 1,
    int PageSize = 20,
    string Sort = "price",
    IReadOnlyList<string>? BrandNames = null);

public sealed record PagedResultDto<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record RecommendationSearchRequest(
    decimal? MinBudget,
    decimal? MaxBudget,
    IReadOnlyList<string>? Brands,
    int CameraWeight,
    int BatteryWeight,
    int GamingWeight,
    int DisplayWeight,
    [property: Range(0, 100)] int SoftwareWeight);

public sealed record CategoryScoreDto(string Category, decimal? Score, string EvidenceStatus);

public sealed record RecommendationDto(
    Guid SmartphoneId,
    string Brand,
    string Model,
    decimal? LowestPrice,
    decimal OverallScore,
    decimal Confidence,
    IReadOnlyList<CategoryScoreDto> CategoryScores,
    IReadOnlyList<string> Strengths,
    IReadOnlyList<string> Weaknesses,
    string Explanation,
    DateTimeOffset? PriceVerifiedAt);

public sealed record ComparisonRequest(IReadOnlyList<Guid> SmartphoneIds);

public sealed record SmartphonePriceDto(
    Guid Id,
    string Retailer,
    decimal Price,
    string Currency,
    string? ProductUrl,
    DateTimeOffset LastVerifiedAt);

public sealed record SmartphoneDetailDto(
    Guid Id,
    string Brand,
    string Model,
    string? ModelNumber,
    DateOnly? ReleaseDate,
    string OperatingSystem,
    string? Processor,
    int? BatteryCapacityMah,
    int? ChargingWattage,
    decimal? DisplaySizeInches,
    string? DisplayTechnology,
    int? RefreshRateHz,
    string? RearCameraSpecifications,
    string? FrontCameraSpecifications,
    string? SoftwareUpdatePolicy,
    IReadOnlyList<VariantDto> Variants,
    IReadOnlyList<SmartphonePriceDto> Prices,
    DateTimeOffset? PriceVerifiedAt);
