using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopSphere.Application.Common.Interfaces;
using ShopSphere.Application.Common.Models;
using ShopSphere.Application.Features.Catalog;
using ShopSphere.Domain.Constants;

namespace ShopSphere.API.Controllers.V1;

[Route("api/v{version:apiVersion}/products")]
public sealed class ProductsController(
    ICatalogService catalogService,
    IFileStorageService fileStorageService,
    IValidator<CreateProductRequest> validator) : BaseApiController
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<ProductListItemDto>>>> GetProducts([FromQuery] ProductQuery query, CancellationToken ct)
    {
        if (query.IncludeInactive && !User.IsInRole(RoleNames.Admin) && !User.IsInRole(RoleNames.SuperAdmin))
            query.IncludeInactive = false;

        return OkResponse(await catalogService.GetProductsAsync(query, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<ProductDetailDto>>> GetById(Guid id, CancellationToken ct)
        => OkResponse(await catalogService.GetProductByIdAsync(id, ct));

    [HttpGet("slug/{slug}")]
    public async Task<ActionResult<ApiResponse<ProductDetailDto>>> GetBySlug(string slug, CancellationToken ct)
        => OkResponse(await catalogService.GetProductBySlugAsync(slug, ct));

    [Authorize(Policy = PolicyNames.RequireAdmin)]
    [HttpPost]
    public async Task<ActionResult<ApiResponse<ProductDetailDto>>> Create([FromBody] CreateProductRequest request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return CreatedResponse(await catalogService.CreateProductAsync(request, ct), "Product created.");
    }

    [Authorize(Policy = PolicyNames.RequireAdmin)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<ProductDetailDto>>> Update(Guid id, [FromBody] CreateProductRequest request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return OkResponse(await catalogService.UpdateProductAsync(id, request, ct), "Product updated.");
    }

    [Authorize(Policy = PolicyNames.RequireAdmin)]
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, CancellationToken ct)
    {
        await catalogService.DeleteProductAsync(id, ct);
        return OkResponse("Product deleted.");
    }

    [Authorize(Policy = PolicyNames.RequireAdmin)]
    [HttpPost("{id:guid}/images")]
    public async Task<ActionResult<ApiResponse<ProductImageDto>>> AddImage(Guid id, [FromBody] ProductImageInput input, CancellationToken ct)
        => OkResponse(await catalogService.AddProductImageAsync(id, input, ct), "Image added.");

    [Authorize(Policy = PolicyNames.RequireAdmin)]
    [HttpPost("{id:guid}/images/upload")]
    [RequestSizeLimit(10_000_000)]
    public async Task<ActionResult<ApiResponse<ProductImageDto>>> UploadImage(
        Guid id,
        IFormFile file,
        [FromQuery] bool isPrimary = false,
        [FromQuery] string? altText = null,
        CancellationToken ct = default)
    {
        if (file is null || file.Length == 0)
            return BadRequest(ApiResponse<ProductImageDto>.Fail("Image file is required."));

        await using var stream = file.OpenReadStream();
        var url = await fileStorageService.UploadAsync(stream, file.FileName, file.ContentType, "products", ct);
        var image = await catalogService.AddProductImageAsync(id, new ProductImageInput(url, altText ?? file.FileName, 1, isPrimary), ct);
        return CreatedResponse(image, "Image uploaded successfully.");
    }

    [Authorize(Policy = PolicyNames.RequireAdmin)]
    [HttpDelete("{id:guid}/images/{imageId:guid}")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteImage(Guid id, Guid imageId, CancellationToken ct)
    {
        await catalogService.DeleteProductImageAsync(id, imageId, ct);
        return OkResponse("Image removed.");
    }
}

[Route("api/v{version:apiVersion}/categories")]
public sealed class CategoriesController(ICatalogService catalogService) : BaseApiController
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CategoryDto>>>> GetAll([FromQuery] bool includeInactive = false, CancellationToken ct = default)
        => OkResponse(await catalogService.GetCategoriesAsync(includeInactive, ct));

    [Authorize(Policy = PolicyNames.RequireAdmin)]
    [HttpPost]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> Create([FromBody] UpsertCategoryRequest request, CancellationToken ct)
        => CreatedResponse(await catalogService.CreateCategoryAsync(request, ct), "Category created.");

    [Authorize(Policy = PolicyNames.RequireAdmin)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> Update(Guid id, [FromBody] UpsertCategoryRequest request, CancellationToken ct)
        => OkResponse(await catalogService.UpdateCategoryAsync(id, request, ct), "Category updated.");

    [Authorize(Policy = PolicyNames.RequireAdmin)]
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, CancellationToken ct)
    {
        await catalogService.DeleteCategoryAsync(id, ct);
        return OkResponse("Category deleted.");
    }
}

[Route("api/v{version:apiVersion}/brands")]
public sealed class BrandsController(ICatalogService catalogService) : BaseApiController
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BrandDto>>>> GetAll([FromQuery] bool includeInactive = false, CancellationToken ct = default)
        => OkResponse(await catalogService.GetBrandsAsync(includeInactive, ct));

    [Authorize(Policy = PolicyNames.RequireAdmin)]
    [HttpPost]
    public async Task<ActionResult<ApiResponse<BrandDto>>> Create([FromBody] UpsertBrandRequest request, CancellationToken ct)
        => CreatedResponse(await catalogService.CreateBrandAsync(request, ct), "Brand created.");

    [Authorize(Policy = PolicyNames.RequireAdmin)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<BrandDto>>> Update(Guid id, [FromBody] UpsertBrandRequest request, CancellationToken ct)
        => OkResponse(await catalogService.UpdateBrandAsync(id, request, ct), "Brand updated.");

    [Authorize(Policy = PolicyNames.RequireAdmin)]
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, CancellationToken ct)
    {
        await catalogService.DeleteBrandAsync(id, ct);
        return OkResponse("Brand deleted.");
    }
}
