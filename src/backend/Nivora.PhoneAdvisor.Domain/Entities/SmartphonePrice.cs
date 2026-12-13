namespace Nivora.PhoneAdvisor.Domain.Entities;

public sealed class SmartphonePrice
{
    public Guid Id { get; set; }
    public Guid SmartphoneVariantId { get; set; }
    public SmartphoneVariant SmartphoneVariant { get; set; } = null!;
    public string Retailer { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Currency { get; set; } = "INR";
    public string? ProductUrl { get; set; }
    public DateTimeOffset LastVerifiedAt { get; set; }
}
