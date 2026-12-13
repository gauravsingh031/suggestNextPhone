using Microsoft.EntityFrameworkCore;
using Nivora.PhoneAdvisor.Application.Dtos;
using Nivora.PhoneAdvisor.Domain.Entities;
using Nivora.PhoneAdvisor.Infrastructure.Persistence;
using Nivora.PhoneAdvisor.Infrastructure.Repositories;

namespace Nivora.PhoneAdvisor.UnitTests;

public sealed class SmartphoneRepositoryPriceFilterTests
{
    [Fact]
    public async Task Search_RequiresMinAndMaxToHoldForTheSamePrice()
    {
        // Prices 10k and 40k: one is below the 20k-30k range, one is above it. No price is inside.
        using var db = CreateContext();
        AddPhone(db, "Straddler", 10000m, 40000m);
        AddPhone(db, "InRange", 25000m);
        await db.SaveChangesAsync();

        var result = await new SmartphoneRepository(db).SearchAsync(
            new SmartphoneSearchRequest(null, null, 20000, 30000, null, null, null, null, null),
            CancellationToken.None);

        var phone = Assert.Single(result.Items);
        Assert.Equal("InRange", phone.Model);
    }

    [Fact]
    public async Task Search_MaxOnlyStillWorks()
    {
        using var db = CreateContext();
        AddPhone(db, "Cheap", 10000m);
        AddPhone(db, "Expensive", 50000m);
        await db.SaveChangesAsync();

        var result = await new SmartphoneRepository(db).SearchAsync(
            new SmartphoneSearchRequest(null, null, null, 30000, null, null, null, null, null),
            CancellationToken.None);

        Assert.Equal("Cheap", Assert.Single(result.Items).Model);
    }

    private static PhoneAdvisorDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<PhoneAdvisorDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static void AddPhone(PhoneAdvisorDbContext db, string model, params decimal[] prices)
    {
        var brand = new Brand { Id = Guid.NewGuid(), Name = $"B-{model}" };
        var phone = new Smartphone { Id = Guid.NewGuid(), Brand = brand, BrandId = brand.Id, Model = model, OperatingSystem = "Android" };
        var variant = new SmartphoneVariant { Id = Guid.NewGuid(), Smartphone = phone, SmartphoneId = phone.Id, RAMGb = 8, StorageGb = 128 };
        foreach (var price in prices)
            variant.Prices.Add(new SmartphonePrice
            {
                Id = Guid.NewGuid(), SmartphoneVariant = variant, SmartphoneVariantId = variant.Id,
                Retailer = "Test", Price = price, LastVerifiedAt = DateTimeOffset.UtcNow
            });
        phone.Variants.Add(variant);
        db.Smartphones.Add(phone);
    }
}
