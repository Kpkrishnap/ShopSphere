using Microsoft.EntityFrameworkCore;
using ShopSphere.Application.Common.Exceptions;
using ShopSphere.Application.Common.Interfaces;
using ShopSphere.Application.Common.Models;
using ShopSphere.Application.Features.Catalog;
using ShopSphere.Domain.Entities.Catalog;
using ShopSphere.Domain.Enums;
using ShopSphere.Domain.Strategies;
using ShopSphere.Domain.ValueObjects;
using ShopSphere.Infrastructure.Persistence;

namespace ShopSphere.Infrastructure.Services;

public sealed class CatalogService(
    ShopSphereDbContext dbContext,
    ICacheService cacheService,
    IDateTimeProvider dateTimeProvider) : ICatalogService
{
    private const string ProductCachePrefix = "catalog:products:";
    private const string CategoryCacheKey = "catalog:categories";
    private const string BrandCacheKey = "catalog:brands";

    public async Task<PagedResult<ProductListItemDto>> GetProductsAsync(ProductQuery query, CancellationToken ct = default)
    {
        var q = dbContext.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Brand)
            .Include(p => p.Discount)
            .Include(p => p.Images)
            .Include(p => p.InventoryItems)
            .AsQueryable();

        if (!query.IncludeInactive)
            q = q.Where(p => p.IsActive);

        if (query.CategoryId.HasValue)
            q = q.Where(p => p.CategoryId == query.CategoryId.Value || p.Category.ParentCategoryId == query.CategoryId.Value);

        if (!string.IsNullOrWhiteSpace(query.CategorySlug))
            q = q.Where(p => p.Category.Slug == query.CategorySlug || (p.Category.ParentCategory != null && p.Category.ParentCategory.Slug == query.CategorySlug));

        if (query.BrandId.HasValue)
            q = q.Where(p => p.BrandId == query.BrandId.Value);

        if (!string.IsNullOrWhiteSpace(query.BrandSlug))
            q = q.Where(p => p.Brand.Slug == query.BrandSlug);

        if (query.MinPrice.HasValue)
            q = q.Where(p => p.BasePrice >= query.MinPrice.Value);

        if (query.MaxPrice.HasValue)
            q = q.Where(p => p.BasePrice <= query.MaxPrice.Value);

        if (query.MinRating.HasValue)
            q = q.Where(p => p.AverageRating >= query.MinRating.Value);

        if (query.IsFeatured.HasValue)
            q = q.Where(p => p.IsFeatured == query.IsFeatured.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(p => p.Name.Contains(term) || p.Sku.Contains(term) || p.Brand.Name.Contains(term) || (p.ShortDescription != null && p.ShortDescription.Contains(term)));
        }

        if (query.InStockOnly == true)
            q = q.Where(p => p.InventoryItems.Any(i => i.QuantityOnHand > i.QuantityReserved));

        q = query.SortBy?.ToLowerInvariant() switch
        {
            "price" => query.SortDescending ? q.OrderByDescending(p => p.BasePrice) : q.OrderBy(p => p.BasePrice),
            "rating" => query.SortDescending ? q.OrderByDescending(p => p.AverageRating) : q.OrderBy(p => p.AverageRating),
            "name" => query.SortDescending ? q.OrderByDescending(p => p.Name) : q.OrderBy(p => p.Name),
            "newest" => q.OrderByDescending(p => p.CreatedAt),
            _ => q.OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.CreatedAt)
        };

        var totalCount = await q.CountAsync(ct);
        var now = dateTimeProvider.UtcNow;

        var rows = await q
            .Skip((Math.Max(1, query.PageNumber) - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        var items = rows.Select(p => new ProductListItemDto(
            p.Id,
            p.Name,
            p.Slug,
            p.Sku,
            p.ShortDescription,
            p.BasePrice,
            CalculateEffectivePrice(p, now),
            p.CompareAtPrice,
            p.IsFeatured,
            p.IsActive,
            p.AverageRating,
            p.ReviewCount,
            p.Category.Name,
            p.Brand.Name,
            p.Images.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.DisplayOrder).FirstOrDefault()?.ImageUrl,
            p.InventoryItems.Sum(i => Math.Max(0, i.QuantityOnHand - i.QuantityReserved)))).ToList();

        return new PagedResult<ProductListItemDto>
        {
            Items = items,
            PageNumber = Math.Max(1, query.PageNumber),
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<ProductDetailDto> GetProductByIdAsync(Guid id, CancellationToken ct = default)
    {
        var cacheKey = $"{ProductCachePrefix}id:{id}";
        var cached = await cacheService.GetAsync<ProductDetailDto>(cacheKey, ct);
        if (cached is not null)
            return cached;

        var product = await LoadProductDetailQuery()
            .FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException("Product", id);

        var dto = MapDetail(product, dateTimeProvider.UtcNow);
        await cacheService.SetAsync(cacheKey, dto, TimeSpan.FromMinutes(5), ct);
        return dto;
    }

    public async Task<ProductDetailDto> GetProductBySlugAsync(string slug, CancellationToken ct = default)
    {
        var cacheKey = $"{ProductCachePrefix}slug:{slug}";
        var cached = await cacheService.GetAsync<ProductDetailDto>(cacheKey, ct);
        if (cached is not null)
            return cached;

        var product = await LoadProductDetailQuery()
            .FirstOrDefaultAsync(p => p.Slug == slug, ct)
            ?? throw new NotFoundException("Product", slug);

        var dto = MapDetail(product, dateTimeProvider.UtcNow);
        await cacheService.SetAsync(cacheKey, dto, TimeSpan.FromMinutes(5), ct);
        return dto;
    }

    public async Task<ProductDetailDto> CreateProductAsync(CreateProductRequest request, CancellationToken ct = default)
    {
        if (await dbContext.Products.AnyAsync(p => p.Sku == request.Sku.Trim(), ct))
            throw new ConflictException($"SKU '{request.Sku}' already exists.");

        var slug = await GenerateUniqueProductSlugAsync(request.Name, ct);

        var product = new Product
        {
            Name = request.Name.Trim(),
            Slug = slug,
            Sku = request.Sku.Trim().ToUpperInvariant(),
            ShortDescription = request.ShortDescription?.Trim(),
            Description = request.Description.Trim(),
            BasePrice = request.BasePrice,
            CompareAtPrice = request.CompareAtPrice,
            TaxRatePercent = request.TaxRatePercent,
            WeightKg = request.WeightKg,
            IsFeatured = request.IsFeatured,
            IsActive = request.IsActive,
            CategoryId = request.CategoryId,
            BrandId = request.BrandId,
            DiscountId = request.DiscountId,
            SpecificationsJson = request.SpecificationsJson
        };

        if (request.Images is { Count: > 0 })
        {
            foreach (var img in request.Images)
            {
                product.Images.Add(new ProductImage
                {
                    ImageUrl = img.ImageUrl,
                    AltText = img.AltText,
                    DisplayOrder = img.DisplayOrder,
                    IsPrimary = img.IsPrimary
                });
            }
        }

        if (request.Variants is { Count: > 0 })
        {
            foreach (var v in request.Variants)
            {
                product.Variants.Add(new ProductVariant
                {
                    Sku = v.Sku.Trim().ToUpperInvariant(),
                    Name = v.Name.Trim(),
                    Color = v.Color,
                    Size = v.Size,
                    PriceAdjustment = v.PriceAdjustment,
                    ImageUrl = v.ImageUrl,
                    IsActive = v.IsActive
                });
            }
        }

        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync(ct);
        await cacheService.RemoveByPrefixAsync(ProductCachePrefix, ct);
        return await GetProductByIdAsync(product.Id, ct);
    }

    public async Task<ProductDetailDto> UpdateProductAsync(Guid id, CreateProductRequest request, CancellationToken ct = default)
    {
        var product = await dbContext.Products
            .Include(p => p.Images)
            .Include(p => p.Variants)
            .FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException("Product", id);

        product.Name = request.Name.Trim();
        product.Sku = request.Sku.Trim().ToUpperInvariant();
        product.ShortDescription = request.ShortDescription?.Trim();
        product.Description = request.Description.Trim();
        product.BasePrice = request.BasePrice;
        product.CompareAtPrice = request.CompareAtPrice;
        product.TaxRatePercent = request.TaxRatePercent;
        product.WeightKg = request.WeightKg;
        product.IsFeatured = request.IsFeatured;
        product.IsActive = request.IsActive;
        product.CategoryId = request.CategoryId;
        product.BrandId = request.BrandId;
        product.DiscountId = request.DiscountId;
        product.SpecificationsJson = request.SpecificationsJson;

        await dbContext.SaveChangesAsync(ct);
        await cacheService.RemoveByPrefixAsync(ProductCachePrefix, ct);
        return await GetProductByIdAsync(id, ct);
    }

    public async Task DeleteProductAsync(Guid id, CancellationToken ct = default)
    {
        var product = await dbContext.Products.FindAsync([id], ct)
            ?? throw new NotFoundException("Product", id);
        dbContext.Products.Remove(product);
        await dbContext.SaveChangesAsync(ct);
        await cacheService.RemoveByPrefixAsync(ProductCachePrefix, ct);
    }

    public async Task<ProductImageDto> AddProductImageAsync(Guid productId, ProductImageInput input, CancellationToken ct = default)
    {
        if (!await dbContext.Products.AnyAsync(p => p.Id == productId, ct))
            throw new NotFoundException("Product", productId);

        if (input.IsPrimary)
        {
            var existing = await dbContext.ProductImages.Where(i => i.ProductId == productId && i.IsPrimary).ToListAsync(ct);
            foreach (var img in existing) img.IsPrimary = false;
        }

        var image = new ProductImage
        {
            ProductId = productId,
            ImageUrl = input.ImageUrl,
            AltText = input.AltText,
            DisplayOrder = input.DisplayOrder,
            IsPrimary = input.IsPrimary
        };

        dbContext.ProductImages.Add(image);
        await dbContext.SaveChangesAsync(ct);
        await cacheService.RemoveByPrefixAsync(ProductCachePrefix, ct);
        return new ProductImageDto(image.Id, image.ImageUrl, image.AltText, image.DisplayOrder, image.IsPrimary);
    }

    public async Task DeleteProductImageAsync(Guid productId, Guid imageId, CancellationToken ct = default)
    {
        var image = await dbContext.ProductImages.FirstOrDefaultAsync(i => i.Id == imageId && i.ProductId == productId, ct)
            ?? throw new NotFoundException("ProductImage", imageId);
        dbContext.ProductImages.Remove(image);
        await dbContext.SaveChangesAsync(ct);
        await cacheService.RemoveByPrefixAsync(ProductCachePrefix, ct);
    }

    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(bool includeInactive = false, CancellationToken ct = default)
    {
        if (!includeInactive)
        {
            var cached = await cacheService.GetAsync<List<CategoryDto>>(CategoryCacheKey, ct);
            if (cached is not null) return cached;
        }

        var query = dbContext.Categories.AsNoTracking().Include(c => c.Products).AsQueryable();
        if (!includeInactive) query = query.Where(c => c.IsActive);

        var items = await query
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Slug, c.Description, c.ImageUrl, c.ParentCategoryId, c.DisplayOrder, c.IsActive, c.Products.Count(p => p.IsActive)))
            .ToListAsync(ct);

        if (!includeInactive)
            await cacheService.SetAsync(CategoryCacheKey, items, TimeSpan.FromMinutes(10), ct);

        return items;
    }

    public async Task<CategoryDto> CreateCategoryAsync(UpsertCategoryRequest request, CancellationToken ct = default)
    {
        var slug = Slugify(request.Name);
        if (await dbContext.Categories.AnyAsync(c => c.Slug == slug, ct))
            slug = $"{slug}-{Guid.NewGuid().ToString()[..6]}";

        var entity = new Category
        {
            Name = request.Name.Trim(),
            Slug = slug,
            Description = request.Description,
            ImageUrl = request.ImageUrl,
            ParentCategoryId = request.ParentCategoryId,
            DisplayOrder = request.DisplayOrder,
            IsActive = request.IsActive
        };

        dbContext.Categories.Add(entity);
        await dbContext.SaveChangesAsync(ct);
        await cacheService.RemoveAsync(CategoryCacheKey, ct);
        return new CategoryDto(entity.Id, entity.Name, entity.Slug, entity.Description, entity.ImageUrl, entity.ParentCategoryId, entity.DisplayOrder, entity.IsActive, 0);
    }

    public async Task<CategoryDto> UpdateCategoryAsync(Guid id, UpsertCategoryRequest request, CancellationToken ct = default)
    {
        var entity = await dbContext.Categories.Include(c => c.Products).FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException("Category", id);

        entity.Name = request.Name.Trim();
        entity.Description = request.Description;
        entity.ImageUrl = request.ImageUrl;
        entity.ParentCategoryId = request.ParentCategoryId;
        entity.DisplayOrder = request.DisplayOrder;
        entity.IsActive = request.IsActive;

        await dbContext.SaveChangesAsync(ct);
        await cacheService.RemoveAsync(CategoryCacheKey, ct);
        return new CategoryDto(entity.Id, entity.Name, entity.Slug, entity.Description, entity.ImageUrl, entity.ParentCategoryId, entity.DisplayOrder, entity.IsActive, entity.Products.Count);
    }

    public async Task DeleteCategoryAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await dbContext.Categories.FindAsync([id], ct) ?? throw new NotFoundException("Category", id);
        dbContext.Categories.Remove(entity);
        await dbContext.SaveChangesAsync(ct);
        await cacheService.RemoveAsync(CategoryCacheKey, ct);
    }

    public async Task<IReadOnlyList<BrandDto>> GetBrandsAsync(bool includeInactive = false, CancellationToken ct = default)
    {
        if (!includeInactive)
        {
            var cached = await cacheService.GetAsync<List<BrandDto>>(BrandCacheKey, ct);
            if (cached is not null) return cached;
        }

        var query = dbContext.Brands.AsNoTracking().Include(b => b.Products).AsQueryable();
        if (!includeInactive) query = query.Where(b => b.IsActive);

        var items = await query
            .OrderBy(b => b.Name)
            .Select(b => new BrandDto(b.Id, b.Name, b.Slug, b.Description, b.LogoUrl, b.WebsiteUrl, b.IsActive, b.Products.Count(p => p.IsActive)))
            .ToListAsync(ct);

        if (!includeInactive)
            await cacheService.SetAsync(BrandCacheKey, items, TimeSpan.FromMinutes(10), ct);

        return items;
    }

    public async Task<BrandDto> CreateBrandAsync(UpsertBrandRequest request, CancellationToken ct = default)
    {
        var slug = Slugify(request.Name);
        if (await dbContext.Brands.AnyAsync(b => b.Slug == slug, ct))
            slug = $"{slug}-{Guid.NewGuid().ToString()[..6]}";

        var entity = new Brand
        {
            Name = request.Name.Trim(),
            Slug = slug,
            Description = request.Description,
            LogoUrl = request.LogoUrl,
            WebsiteUrl = request.WebsiteUrl,
            IsActive = request.IsActive
        };

        dbContext.Brands.Add(entity);
        await dbContext.SaveChangesAsync(ct);
        await cacheService.RemoveAsync(BrandCacheKey, ct);
        return new BrandDto(entity.Id, entity.Name, entity.Slug, entity.Description, entity.LogoUrl, entity.WebsiteUrl, entity.IsActive, 0);
    }

    public async Task<BrandDto> UpdateBrandAsync(Guid id, UpsertBrandRequest request, CancellationToken ct = default)
    {
        var entity = await dbContext.Brands.Include(b => b.Products).FirstOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new NotFoundException("Brand", id);

        entity.Name = request.Name.Trim();
        entity.Description = request.Description;
        entity.LogoUrl = request.LogoUrl;
        entity.WebsiteUrl = request.WebsiteUrl;
        entity.IsActive = request.IsActive;

        await dbContext.SaveChangesAsync(ct);
        await cacheService.RemoveAsync(BrandCacheKey, ct);
        return new BrandDto(entity.Id, entity.Name, entity.Slug, entity.Description, entity.LogoUrl, entity.WebsiteUrl, entity.IsActive, entity.Products.Count);
    }

    public async Task DeleteBrandAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await dbContext.Brands.FindAsync([id], ct) ?? throw new NotFoundException("Brand", id);
        dbContext.Brands.Remove(entity);
        await dbContext.SaveChangesAsync(ct);
        await cacheService.RemoveAsync(BrandCacheKey, ct);
    }

    public async Task<PagedResult<ReviewDto>> GetProductReviewsAsync(Guid productId, PaginationQuery query, CancellationToken ct = default)
    {
        var q = dbContext.ProductReviews.AsNoTracking()
            .Include(r => r.Product)
            .Include(r => r.User)
            .Where(r => r.ProductId == productId && r.Status == ReviewStatus.Approved)
            .OrderByDescending(r => r.CreatedAt);

        var total = await q.CountAsync(ct);
        var items = await q.Skip((Math.Max(1, query.PageNumber) - 1) * query.PageSize).Take(query.PageSize)
            .Select(r => new ReviewDto(r.Id, r.ProductId, r.Product.Name, r.UserId, $"{r.User.FirstName} {r.User.LastName}", r.Rating, r.Title, r.Comment, r.IsVerifiedPurchase, r.Status, r.HelpfulCount, r.CreatedAt))
            .ToListAsync(ct);

        return new PagedResult<ReviewDto> { Items = items, PageNumber = Math.Max(1, query.PageNumber), PageSize = query.PageSize, TotalCount = total };
    }

    public async Task<PagedResult<ReviewDto>> GetAllReviewsForModerationAsync(ReviewStatus? status, PaginationQuery query, CancellationToken ct = default)
    {
        var q = dbContext.ProductReviews.AsNoTracking()
            .Include(r => r.Product)
            .Include(r => r.User)
            .AsQueryable();

        if (status.HasValue) q = q.Where(r => r.Status == status.Value);

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(r => r.CreatedAt)
            .Skip((Math.Max(1, query.PageNumber) - 1) * query.PageSize).Take(query.PageSize)
            .Select(r => new ReviewDto(r.Id, r.ProductId, r.Product.Name, r.UserId, $"{r.User.FirstName} {r.User.LastName}", r.Rating, r.Title, r.Comment, r.IsVerifiedPurchase, r.Status, r.HelpfulCount, r.CreatedAt))
            .ToListAsync(ct);

        return new PagedResult<ReviewDto> { Items = items, PageNumber = Math.Max(1, query.PageNumber), PageSize = query.PageSize, TotalCount = total };
    }

    public async Task<ReviewDto> CreateReviewAsync(Guid userId, CreateReviewRequest request, CancellationToken ct = default)
    {
        var product = await dbContext.Products.FindAsync([request.ProductId], ct)
            ?? throw new NotFoundException("Product", request.ProductId);

        if (await dbContext.ProductReviews.AnyAsync(r => r.ProductId == request.ProductId && r.UserId == userId, ct))
            throw new ConflictException("You have already reviewed this product.");

        var isVerified = await dbContext.Orders
            .AnyAsync(o => o.UserId == userId && o.Status == OrderStatus.Delivered && o.Items.Any(i => i.ProductId == request.ProductId), ct);

        var review = new ProductReview
        {
            ProductId = request.ProductId,
            UserId = userId,
            Rating = request.Rating,
            Title = request.Title.Trim(),
            Comment = request.Comment.Trim(),
            IsVerifiedPurchase = isVerified,
            Status = ReviewStatus.Approved
        };

        dbContext.ProductReviews.Add(review);
        await dbContext.SaveChangesAsync(ct);
        await RecalculateProductRatingAsync(request.ProductId, ct);

        var user = await dbContext.Users.FindAsync([userId], ct);
        return new ReviewDto(review.Id, product.Id, product.Name, userId, $"{user?.FirstName} {user?.LastName}".Trim(), review.Rating, review.Title, review.Comment, review.IsVerifiedPurchase, review.Status, review.HelpfulCount, review.CreatedAt);
    }

    public async Task<ReviewDto> ModerateReviewAsync(Guid reviewId, ModerateReviewRequest request, CancellationToken ct = default)
    {
        var review = await dbContext.ProductReviews.Include(r => r.Product).Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Id == reviewId, ct)
            ?? throw new NotFoundException("ProductReview", reviewId);

        review.Status = request.Status;
        review.ModerationNotes = request.ModerationNotes;
        await dbContext.SaveChangesAsync(ct);
        await RecalculateProductRatingAsync(review.ProductId, ct);

        return new ReviewDto(review.Id, review.ProductId, review.Product.Name, review.UserId, $"{review.User.FirstName} {review.User.LastName}", review.Rating, review.Title, review.Comment, review.IsVerifiedPurchase, review.Status, review.HelpfulCount, review.CreatedAt);
    }

    private async Task RecalculateProductRatingAsync(Guid productId, CancellationToken ct)
    {
        var stats = await dbContext.ProductReviews
            .Where(r => r.ProductId == productId && r.Status == ReviewStatus.Approved)
            .GroupBy(r => r.ProductId)
            .Select(g => new { Avg = g.Average(r => r.Rating), Count = g.Count() })
            .FirstOrDefaultAsync(ct);

        var product = await dbContext.Products.FindAsync([productId], ct);
        if (product is not null)
        {
            product.AverageRating = stats is null ? 0 : Math.Round((decimal)stats.Avg, 1);
            product.ReviewCount = stats?.Count ?? 0;
            await dbContext.SaveChangesAsync(ct);
            await cacheService.RemoveByPrefixAsync(ProductCachePrefix, ct);
        }
    }

    private IQueryable<Product> LoadProductDetailQuery()
        => dbContext.Products.AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Brand)
            .Include(p => p.Discount)
            .Include(p => p.Images)
            .Include(p => p.Variants)
            .Include(p => p.InventoryItems);

    private static ProductDetailDto MapDetail(Product p, DateTimeOffset now) => new(
        p.Id,
        p.Name,
        p.Slug,
        p.Sku,
        p.ShortDescription,
        p.Description,
        p.BasePrice,
        CalculateEffectivePrice(p, now),
        p.CompareAtPrice,
        p.TaxRatePercent,
        p.WeightKg,
        p.IsFeatured,
        p.IsActive,
        p.AverageRating,
        p.ReviewCount,
        p.SpecificationsJson,
        p.CategoryId,
        p.Category.Name,
        p.BrandId,
        p.Brand.Name,
        p.InventoryItems.Sum(i => Math.Max(0, i.QuantityOnHand - i.QuantityReserved)),
        p.Images.OrderBy(i => i.DisplayOrder).Select(i => new ProductImageDto(i.Id, i.ImageUrl, i.AltText, i.DisplayOrder, i.IsPrimary)).ToList(),
        p.Variants.Where(v => v.IsActive).Select(v => new ProductVariantDto(
            v.Id, v.Sku, v.Name, v.Color, v.Size, v.PriceAdjustment, v.ImageUrl, v.IsActive,
            p.InventoryItems.Where(i => i.ProductVariantId == v.Id).Sum(i => Math.Max(0, i.QuantityOnHand - i.QuantityReserved)))).ToList());

    internal static decimal CalculateEffectivePrice(Product p, DateTimeOffset now)
    {
        if (p.Discount is null || !p.Discount.IsActive || now < p.Discount.StartDate || now > p.Discount.EndDate)
            return p.BasePrice;

        var strategy = PricingStrategyFactory.Create(p.Discount.DiscountType, p.Discount.DiscountValue);
        return strategy.ApplyDiscount(Money.Inr(p.BasePrice)).Amount;
    }

    private async Task<string> GenerateUniqueProductSlugAsync(string name, CancellationToken ct)
    {
        var baseSlug = Slugify(name);
        if (!await dbContext.Products.AnyAsync(p => p.Slug == baseSlug, ct)) return baseSlug;
        return $"{baseSlug}-{Guid.NewGuid().ToString()[..6]}";
    }

    private static string Slugify(string value)
        => string.Join('-', value.Trim().ToLowerInvariant()
            .Where(c => char.IsLetterOrDigit(c) || c == ' ' || c == '-')
            .Aggregate(string.Empty, (acc, c) => acc + c)
            .Split([' ', '-'], StringSplitOptions.RemoveEmptyEntries));
}

