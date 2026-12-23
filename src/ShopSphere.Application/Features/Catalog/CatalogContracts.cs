using FluentValidation;
using ShopSphere.Application.Common.Models;
using ShopSphere.Domain.Enums;

namespace ShopSphere.Application.Features.Catalog;

public sealed class ProductQuery : PaginationQuery
{
    public Guid? CategoryId { get; set; }
    public string? CategorySlug { get; set; }
    public Guid? BrandId { get; set; }
    public string? BrandSlug { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public decimal? MinRating { get; set; }
    public bool? IsFeatured { get; set; }
    public bool? InStockOnly { get; set; }
    public bool IncludeInactive { get; set; }
}

public sealed record CategoryDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    string? ImageUrl,
    Guid? ParentCategoryId,
    int DisplayOrder,
    bool IsActive,
    int ProductCount);

public sealed record UpsertCategoryRequest(
    string Name,
    string? Description,
    string? ImageUrl,
    Guid? ParentCategoryId,
    int DisplayOrder,
    bool IsActive = true);

public sealed record BrandDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    string? LogoUrl,
    string? WebsiteUrl,
    bool IsActive,
    int ProductCount);

public sealed record UpsertBrandRequest(
    string Name,
    string? Description,
    string? LogoUrl,
    string? WebsiteUrl,
    bool IsActive = true);

public sealed record ProductImageDto(Guid Id, string ImageUrl, string? AltText, int DisplayOrder, bool IsPrimary);

public sealed record ProductVariantDto(
    Guid Id,
    string Sku,
    string Name,
    string? Color,
    string? Size,
    decimal PriceAdjustment,
    string? ImageUrl,
    bool IsActive,
    int AvailableStock);

public sealed record ProductListItemDto(
    Guid Id,
    string Name,
    string Slug,
    string Sku,
    string? ShortDescription,
    decimal BasePrice,
    decimal EffectivePrice,
    decimal? CompareAtPrice,
    bool IsFeatured,
    bool IsActive,
    decimal AverageRating,
    int ReviewCount,
    string CategoryName,
    string BrandName,
    string? PrimaryImageUrl,
    int TotalAvailableStock);

public sealed record ProductDetailDto(
    Guid Id,
    string Name,
    string Slug,
    string Sku,
    string? ShortDescription,
    string Description,
    decimal BasePrice,
    decimal EffectivePrice,
    decimal? CompareAtPrice,
    decimal TaxRatePercent,
    decimal? WeightKg,
    bool IsFeatured,
    bool IsActive,
    decimal AverageRating,
    int ReviewCount,
    string? SpecificationsJson,
    Guid CategoryId,
    string CategoryName,
    Guid BrandId,
    string BrandName,
    int TotalAvailableStock,
    IReadOnlyList<ProductImageDto> Images,
    IReadOnlyList<ProductVariantDto> Variants);

public sealed record CreateProductRequest(
    string Name,
    string Sku,
    string? ShortDescription,
    string Description,
    decimal BasePrice,
    decimal? CompareAtPrice,
    decimal TaxRatePercent,
    decimal? WeightKg,
    bool IsFeatured,
    bool IsActive,
    Guid CategoryId,
    Guid BrandId,
    Guid? DiscountId,
    string? SpecificationsJson,
    IReadOnlyList<ProductImageInput>? Images,
    IReadOnlyList<ProductVariantInput>? Variants);

public sealed record ProductImageInput(string ImageUrl, string? AltText, int DisplayOrder, bool IsPrimary);
public sealed record ProductVariantInput(string Sku, string Name, string? Color, string? Size, decimal PriceAdjustment, string? ImageUrl, bool IsActive = true);

public sealed record ReviewDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    Guid UserId,
    string AuthorName,
    int Rating,
    string Title,
    string Comment,
    bool IsVerifiedPurchase,
    ReviewStatus Status,
    int HelpfulCount,
    DateTimeOffset CreatedAt);

public sealed record CreateReviewRequest(Guid ProductId, int Rating, string Title, string Comment);
public sealed record ModerateReviewRequest(ReviewStatus Status, string? ModerationNotes);

public sealed class CreateProductValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(220);
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.BasePrice).GreaterThan(0);
        RuleFor(x => x.TaxRatePercent).InclusiveBetween(0, 100);
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.BrandId).NotEmpty();
    }
}

public sealed class CreateReviewValidator : AbstractValidator<CreateReviewRequest>
{
    public CreateReviewValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Rating).InclusiveBetween(1, 5);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Comment).NotEmpty().MaximumLength(2000);
    }
}

public interface ICatalogService
{
    Task<PagedResult<ProductListItemDto>> GetProductsAsync(ProductQuery query, CancellationToken ct = default);
    Task<ProductDetailDto> GetProductByIdAsync(Guid id, CancellationToken ct = default);
    Task<ProductDetailDto> GetProductBySlugAsync(string slug, CancellationToken ct = default);
    Task<ProductDetailDto> CreateProductAsync(CreateProductRequest request, CancellationToken ct = default);
    Task<ProductDetailDto> UpdateProductAsync(Guid id, CreateProductRequest request, CancellationToken ct = default);
    Task DeleteProductAsync(Guid id, CancellationToken ct = default);
    Task<ProductImageDto> AddProductImageAsync(Guid productId, ProductImageInput input, CancellationToken ct = default);
    Task DeleteProductImageAsync(Guid productId, Guid imageId, CancellationToken ct = default);

    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(bool includeInactive = false, CancellationToken ct = default);
    Task<CategoryDto> CreateCategoryAsync(UpsertCategoryRequest request, CancellationToken ct = default);
    Task<CategoryDto> UpdateCategoryAsync(Guid id, UpsertCategoryRequest request, CancellationToken ct = default);
    Task DeleteCategoryAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<BrandDto>> GetBrandsAsync(bool includeInactive = false, CancellationToken ct = default);
    Task<BrandDto> CreateBrandAsync(UpsertBrandRequest request, CancellationToken ct = default);
    Task<BrandDto> UpdateBrandAsync(Guid id, UpsertBrandRequest request, CancellationToken ct = default);
    Task DeleteBrandAsync(Guid id, CancellationToken ct = default);

    Task<PagedResult<ReviewDto>> GetProductReviewsAsync(Guid productId, PaginationQuery query, CancellationToken ct = default);
    Task<PagedResult<ReviewDto>> GetAllReviewsForModerationAsync(ReviewStatus? status, PaginationQuery query, CancellationToken ct = default);
    Task<ReviewDto> CreateReviewAsync(Guid userId, CreateReviewRequest request, CancellationToken ct = default);
    Task<ReviewDto> ModerateReviewAsync(Guid reviewId, ModerateReviewRequest request, CancellationToken ct = default);
}

