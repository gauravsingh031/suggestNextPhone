namespace Nivora.PhoneAdvisor.Domain.Entities;

public sealed class SmartphoneVariant
{
    public Guid Id { get; set; }
    public Guid SmartphoneId { get; set; }
    public Smartphone Smartphone { get; set; } = null!;
    public int RAMGb { get; set; }
    public int StorageGb { get; set; }
    public string? Color { get; set; }
    public string Region { get; set; } = "IN";
    public string? SKU { get; set; }
    public ICollection<SmartphonePrice> Prices { get; set; } = [];
}
