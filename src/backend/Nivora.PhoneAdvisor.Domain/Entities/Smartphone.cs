namespace Nivora.PhoneAdvisor.Domain.Entities;

public sealed class Smartphone
{
    public Guid Id { get; set; }
    public Guid BrandId { get; set; }
    public Brand Brand { get; set; } = null!;
    public string Model { get; set; } = string.Empty;
    public string? ModelNumber { get; set; }
    public DateOnly? ReleaseDate { get; set; }
    public string OperatingSystem { get; set; } = string.Empty;
    public string? Processor { get; set; }
    public int? BatteryCapacityMah { get; set; }
    public int? ChargingWattage { get; set; }
    public decimal? DisplaySizeInches { get; set; }
    public string? DisplayTechnology { get; set; }
    public int? RefreshRateHz { get; set; }
    public string? RearCameraSpecifications { get; set; }
    public string? FrontCameraSpecifications { get; set; }
    public string? SoftwareUpdatePolicy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public ICollection<SmartphoneVariant> Variants { get; set; } = [];
}
