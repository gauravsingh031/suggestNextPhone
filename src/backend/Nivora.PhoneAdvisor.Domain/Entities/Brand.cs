namespace Nivora.PhoneAdvisor.Domain.Entities;

public sealed class Brand
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ICollection<Smartphone> Smartphones { get; set; } = [];
}
