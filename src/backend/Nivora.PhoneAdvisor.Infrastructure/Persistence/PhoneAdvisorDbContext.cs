using Microsoft.EntityFrameworkCore;
using Nivora.PhoneAdvisor.Domain.Entities;

namespace Nivora.PhoneAdvisor.Infrastructure.Persistence;

public sealed class PhoneAdvisorDbContext(DbContextOptions<PhoneAdvisorDbContext> options)
    : DbContext(options)
{
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Smartphone> Smartphones => Set<Smartphone>();
    public DbSet<SmartphoneVariant> SmartphoneVariants => Set<SmartphoneVariant>();
    public DbSet<SmartphonePrice> SmartphonePrices => Set<SmartphonePrice>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<ReviewInsight> ReviewInsights => Set<ReviewInsight>();
    public DbSet<ReviewAnalysis> ReviewAnalyses => Set<ReviewAnalysis>();
    public DbSet<RecommendationHistory> RecommendationHistories => Set<RecommendationHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Brand>(entity =>
        {
            entity.HasIndex(x => x.Name).IsUnique();
            entity.Property(x => x.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<Smartphone>(entity =>
        {
            entity.HasIndex(x => x.Model);
            entity.HasIndex(x => x.ReleaseDate);
            entity.Property(x => x.Model).HasMaxLength(200);
            entity.Property(x => x.OperatingSystem).HasMaxLength(100);
            entity.Property(x => x.DisplaySizeInches).HasPrecision(3, 1);
            entity.HasOne(x => x.Brand)
                .WithMany(x => x.Smartphones)
                .HasForeignKey(x => x.BrandId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SmartphoneVariant>(entity =>
        {
            entity.HasIndex(x => new { x.RAMGb, x.StorageGb });
            entity.Property(x => x.Region).HasMaxLength(10);
        });

        modelBuilder.Entity<SmartphonePrice>(entity =>
        {
            entity.HasIndex(x => x.LastVerifiedAt);
            entity.Property(x => x.Retailer).HasMaxLength(100);
            entity.Property(x => x.Price).HasPrecision(12, 2);
            entity.Property(x => x.Currency).HasMaxLength(3);
        });

        modelBuilder.Entity<Review>(entity =>
        {
            // Unique per smartphone: one video can legitimately review several phones.
            entity.HasIndex(x => new { x.SmartphoneId, x.Source, x.ExternalReviewId }).IsUnique();
            entity.HasIndex(x => x.PublishedAt);
            entity.Property(x => x.Source).HasMaxLength(100);
            entity.Property(x => x.SourceUrl).HasMaxLength(2048);
            entity.HasOne(x => x.Smartphone)
                .WithMany()
                .HasForeignKey(x => x.SmartphoneId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReviewInsight>(entity =>
        {
            entity.HasIndex(x => new { x.ReviewId, x.Category });
            entity.Property(x => x.Category).HasMaxLength(100);
            entity.Property(x => x.Sentiment).HasMaxLength(20);
            entity.HasOne(x => x.Review)
                .WithMany(x => x.Insights)
                .HasForeignKey(x => x.ReviewId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReviewAnalysis>(entity =>
        {
            entity.HasIndex(x => new { x.SmartphoneId, x.Category, x.GeneratedAt });
            entity.Property(x => x.Category).HasMaxLength(100);
            entity.HasOne(x => x.Smartphone)
                .WithMany()
                .HasForeignKey(x => x.SmartphoneId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RecommendationHistory>(entity =>
        {
            entity.HasIndex(x => x.CreatedAt);
            entity.Property(x => x.SearchCriteria).HasColumnType("jsonb");
            entity.Property(x => x.RecommendedSmartphones).HasColumnType("jsonb");
        });

        SeedDevelopmentData(modelBuilder);
    }

    private static void SeedDevelopmentData(ModelBuilder modelBuilder)
    {
        var samsung = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var xiaomi = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var google = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var oneplus = Guid.Parse("44444444-4444-4444-4444-444444444444");

        modelBuilder.Entity<Brand>().HasData(
            new Brand { Id = samsung, Name = "Samsung" },
            new Brand { Id = xiaomi, Name = "Xiaomi" },
            new Brand { Id = google, Name = "Google" },
            new Brand { Id = oneplus, Name = "OnePlus" });

        var seedPhones = new[]
        {
            new { Id = Guid.Parse("10000000-0000-0000-0000-000000000001"), BrandId = samsung, Model = "Galaxy A35 5G", Os = "Android", Processor = "Exynos 1380", Battery = 5000, Charging = 25, Display = 6.6m, Refresh = 120, Release = new DateOnly(2024, 3, 11), Price = 27999m },
            new { Id = Guid.Parse("10000000-0000-0000-0000-000000000002"), BrandId = xiaomi, Model = "Redmi Note 13 Pro+", Os = "Android", Processor = "MediaTek Dimensity 7200 Ultra", Battery = 5000, Charging = 120, Display = 6.67m, Refresh = 120, Release = new DateOnly(2024, 1, 4), Price = 31999m },
            new { Id = Guid.Parse("10000000-0000-0000-0000-000000000003"), BrandId = google, Model = "Pixel 8a", Os = "Android", Processor = "Google Tensor G3", Battery = 4492, Charging = 18, Display = 6.1m, Refresh = 120, Release = new DateOnly(2024, 5, 7), Price = 49999m },
            new { Id = Guid.Parse("10000000-0000-0000-0000-000000000004"), BrandId = oneplus, Model = "Nord CE 3", Os = "Android", Processor = "Qualcomm Snapdragon 782G", Battery = 5000, Charging = 80, Display = 6.7m, Refresh = 120, Release = new DateOnly(2023, 7, 1), Price = 24999m }
        };

        foreach (var phone in seedPhones)
        {
            modelBuilder.Entity<Smartphone>().HasData(new Smartphone
            {
                Id = phone.Id,
                BrandId = phone.BrandId,
                Model = phone.Model,
                OperatingSystem = phone.Os,
                Processor = phone.Processor,
                BatteryCapacityMah = phone.Battery,
                ChargingWattage = phone.Charging,
                DisplaySizeInches = phone.Display,
                RefreshRateHz = phone.Refresh,
                ReleaseDate = phone.Release,
                CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
                UpdatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
            });

            var variantId = Guid.Parse($"20000000-0000-0000-0000-{phone.Id.ToString()[^12..]}");
            modelBuilder.Entity<SmartphoneVariant>().HasData(new SmartphoneVariant
            {
                Id = variantId,
                SmartphoneId = phone.Id,
                RAMGb = 8,
                StorageGb = 128,
                Region = "IN",
                SKU = $"DEV-{phone.Model.Replace(" ", "-").ToUpperInvariant()}-8-128"
            });

            modelBuilder.Entity<SmartphonePrice>().HasData(new SmartphonePrice
            {
                Id = Guid.Parse($"30000000-0000-0000-0000-{phone.Id.ToString()[^12..]}"),
                SmartphoneVariantId = variantId,
                Retailer = "Development seed data",
                Price = phone.Price,
                Currency = "INR",
                ProductUrl = null,
                LastVerifiedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
            });
        }
    }
}
