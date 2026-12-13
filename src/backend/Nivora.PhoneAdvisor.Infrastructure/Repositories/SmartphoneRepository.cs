using Microsoft.EntityFrameworkCore;
using Nivora.PhoneAdvisor.Application.Abstractions;
using Nivora.PhoneAdvisor.Application.Dtos;
using Nivora.PhoneAdvisor.Infrastructure.Persistence;

namespace Nivora.PhoneAdvisor.Infrastructure.Repositories;

public sealed class SmartphoneRepository(PhoneAdvisorDbContext dbContext) : ISmartphoneRepository
{
    public async Task<PagedResultDto<SmartphoneSummaryDto>> SearchAsync(
        SmartphoneSearchRequest request,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Smartphones
            .AsNoTracking()
            .Include(x => x.Brand)
            .Include(x => x.Variants)
            .ThenInclude(x => x.Prices)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Model))
            query = query.Where(x => EF.Functions.ILike(x.Model, $"%{request.Model.Trim()}%"));
        if (request.BrandId.HasValue)
            query = query.Where(x => x.BrandId == request.BrandId.Value);
        if (!string.IsNullOrWhiteSpace(request.Processor))
            query = query.Where(x => x.Processor != null && EF.Functions.ILike(x.Processor, $"%{request.Processor.Trim()}%"));
        if (!string.IsNullOrWhiteSpace(request.OperatingSystem))
            query = query.Where(x => EF.Functions.ILike(x.OperatingSystem, $"%{request.OperatingSystem.Trim()}%"));
        if (request.ReleaseYear.HasValue)
            query = query.Where(x => x.ReleaseDate.HasValue && x.ReleaseDate.Value.Year == request.ReleaseYear.Value);
        if (request.RAMGb.HasValue)
            query = query.Where(x => x.Variants.Any(v => v.RAMGb == request.RAMGb.Value));
        if (request.StorageGb.HasValue)
            query = query.Where(x => x.Variants.Any(v => v.StorageGb == request.StorageGb.Value));
        if (request.MinPrice.HasValue || request.MaxPrice.HasValue)
        {
            // Both bounds must hold for the SAME price record, otherwise a phone with one
            // price below the range and another above it would wrongly match.
            var min = request.MinPrice;
            var max = request.MaxPrice;
            query = query.Where(x => x.Variants.Any(v => v.Prices.Any(p =>
                (min == null || p.Price >= min) && (max == null || p.Price <= max))));
        }
        if (request.BrandNames is { Count: > 0 })
            query = query.Where(x => request.BrandNames.Any(
                brand => EF.Functions.ILike(x.Brand.Name, $"%{brand.Trim()}%")));

        var total = await query.CountAsync(cancellationToken);
        query = request.Sort.ToLowerInvariant() switch
        {
            "release" or "release-date" => query.OrderByDescending(x => x.ReleaseDate),
            "name" or "model" => query.OrderBy(x => x.Model),
            _ => query.OrderBy(x => x.Variants.SelectMany(v => v.Prices).Min(p => p.Price))
        };

        var items = await query
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var dtos = items.Select(ToSummary).ToList();
        return new PagedResultDto<SmartphoneSummaryDto>(dtos, request.Page, request.PageSize, total);
    }

    public async Task<SmartphoneSummaryDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var phone = await dbContext.Smartphones
            .AsNoTracking()
            .Include(x => x.Brand)
            .Include(x => x.Variants)
            .ThenInclude(x => x.Prices)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return phone is null ? null : ToSummary(phone);
    }

    public async Task<SmartphoneDetailDto?> GetDetailByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var phone = await dbContext.Smartphones
            .AsNoTracking()
            .Include(x => x.Brand)
            .Include(x => x.Variants)
            .ThenInclude(x => x.Prices)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (phone is null) return null;

        var prices = phone.Variants
            .SelectMany(variant => variant.Prices)
            .Select(price => new SmartphonePriceDto(
                price.Id,
                price.Retailer,
                price.Price,
                price.Currency,
                price.ProductUrl,
                price.LastVerifiedAt))
            .OrderByDescending(price => price.LastVerifiedAt)
            .ToList();

        var variants = phone.Variants.Select(variant =>
        {
            var latest = variant.Prices.OrderByDescending(x => x.LastVerifiedAt).FirstOrDefault();
            return new VariantDto(
                variant.Id,
                variant.RAMGb,
                variant.StorageGb,
                variant.Color,
                latest?.Price,
                latest?.LastVerifiedAt);
        }).ToList();

        return new SmartphoneDetailDto(
            phone.Id,
            phone.Brand.Name,
            phone.Model,
            phone.ModelNumber,
            phone.ReleaseDate,
            phone.OperatingSystem,
            phone.Processor,
            phone.BatteryCapacityMah,
            phone.ChargingWattage,
            phone.DisplaySizeInches,
            phone.DisplayTechnology,
            phone.RefreshRateHz,
            phone.RearCameraSpecifications,
            phone.FrontCameraSpecifications,
            phone.SoftwareUpdatePolicy,
            variants,
            prices,
            prices.Count == 0 ? null : prices.Max(x => (DateTimeOffset?)x.LastVerifiedAt));
    }

    private static SmartphoneSummaryDto ToSummary(Domain.Entities.Smartphone phone)
    {
        var allPrices = phone.Variants.SelectMany(x => x.Prices).ToList();
        var lowestPrice = allPrices.Count == 0 ? null : allPrices.Min(x => (decimal?)x.Price);
        var newestVerification = allPrices.Count == 0 ? null : allPrices.Max(x => (DateTimeOffset?)x.LastVerifiedAt);
        var variants = phone.Variants.Select(variant =>
        {
            var latest = variant.Prices.OrderByDescending(x => x.LastVerifiedAt).FirstOrDefault();
            return new VariantDto(variant.Id, variant.RAMGb, variant.StorageGb, variant.Color, latest?.Price, latest?.LastVerifiedAt);
        }).ToList();

        return new SmartphoneSummaryDto(
            phone.Id,
            phone.Brand.Name,
            phone.Model,
            phone.OperatingSystem,
            phone.BatteryCapacityMah,
            phone.DisplaySizeInches,
            phone.Processor,
            variants,
            lowestPrice,
            newestVerification);
    }
}
