using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopSphere.Application.Common.Models;
using ShopSphere.Application.Features.Catalog;
using ShopSphere.Application.Features.Shopping;
using ShopSphere.Domain.Constants;
using ShopSphere.Domain.Enums;

namespace ShopSphere.API.Controllers.V1;

[Route("api/v{version:apiVersion}/reviews")]
public sealed class ReviewsController(
    ICatalogService catalogService,
    IValidator<CreateReviewRequest> validator) : BaseApiController
{
    [HttpGet("product/{productId:guid}")]
    public async Task<ActionResult<ApiResponse<PagedResult<ReviewDto>>>> GetByProduct(Guid productId, [FromQuery] PaginationQuery query, CancellationToken ct)
        => OkResponse(await catalogService.GetProductReviewsAsync(productId, query, ct));

    [Authorize(Policy = PolicyNames.RequireAdmin)]
    [HttpGet("moderation")]
    public async Task<ActionResult<ApiResponse<PagedResult<ReviewDto>>>> GetForModeration([FromQuery] ReviewStatus? status, [FromQuery] PaginationQuery query, CancellationToken ct)
        => OkResponse(await catalogService.GetAllReviewsForModerationAsync(status, query, ct));

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<ApiResponse<ReviewDto>>> Create([FromBody] CreateReviewRequest request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return CreatedResponse(await catalogService.CreateReviewAsync(CurrentUserId, request, ct), "Review submitted.");
    }

    [Authorize(Policy = PolicyNames.RequireAdmin)]
    [HttpPut("{id:guid}/moderate")]
    public async Task<ActionResult<ApiResponse<ReviewDto>>> Moderate(Guid id, [FromBody] ModerateReviewRequest request, CancellationToken ct)
        => OkResponse(await catalogService.ModerateReviewAsync(id, request, ct), "Review updated.");
}

[Authorize]
[Route("api/v{version:apiVersion}/cart")]
public sealed class CartController(
    IShoppingService shoppingService,
    IValidator<AddCartItemRequest> validator) : BaseApiController
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<CartDto>>> GetCart(CancellationToken ct)
        => OkResponse(await shoppingService.GetCartAsync(CurrentUserId, ct));

    [HttpPost("items")]
    public async Task<ActionResult<ApiResponse<CartDto>>> AddItem([FromBody] AddCartItemRequest request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return OkResponse(await shoppingService.AddCartItemAsync(CurrentUserId, request, ct), "Item added to cart.");
    }

    [HttpPut("items/{id:guid}")]
    public async Task<ActionResult<ApiResponse<CartDto>>> UpdateItem(Guid id, [FromBody] UpdateCartItemRequest request, CancellationToken ct)
        => OkResponse(await shoppingService.UpdateCartItemAsync(CurrentUserId, id, request, ct), "Cart updated.");

    [HttpDelete("items/{id:guid}")]
    public async Task<ActionResult<ApiResponse<CartDto>>> RemoveItem(Guid id, CancellationToken ct)
        => OkResponse(await shoppingService.RemoveCartItemAsync(CurrentUserId, id, ct), "Item removed from cart.");

    [HttpDelete]
    public async Task<ActionResult<ApiResponse<object>>> Clear(CancellationToken ct)
    {
        await shoppingService.ClearCartAsync(CurrentUserId, ct);
        return OkResponse("Cart cleared.");
    }
}

[Authorize]
[Route("api/v{version:apiVersion}/wishlist")]
public sealed class WishlistController(IShoppingService shoppingService) : BaseApiController
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<WishlistDto>>> Get(CancellationToken ct)
        => OkResponse(await shoppingService.GetWishlistAsync(CurrentUserId, ct));

    [HttpPost("items")]
    public async Task<ActionResult<ApiResponse<WishlistDto>>> Add([FromBody] AddWishlistItemRequest request, CancellationToken ct)
        => OkResponse(await shoppingService.AddWishlistItemAsync(CurrentUserId, request, ct), "Added to wishlist.");

    [HttpDelete("items/{id:guid}")]
    public async Task<ActionResult<ApiResponse<WishlistDto>>> Remove(Guid id, CancellationToken ct)
        => OkResponse(await shoppingService.RemoveWishlistItemAsync(CurrentUserId, id, ct), "Removed from wishlist.");
}

[Authorize]
[Route("api/v{version:apiVersion}/customer")]
public sealed class CustomerController(
    IShoppingService shoppingService,
    IValidator<UpsertAddressRequest> addressValidator) : BaseApiController
{
    [HttpGet("profile")]
    public async Task<ActionResult<ApiResponse<CustomerProfileDto>>> GetProfile(CancellationToken ct)
        => OkResponse(await shoppingService.GetProfileAsync(CurrentUserId, ct));

    [HttpPut("profile")]
    public async Task<ActionResult<ApiResponse<CustomerProfileDto>>> UpdateProfile([FromBody] UpdateProfileRequest request, CancellationToken ct)
        => OkResponse(await shoppingService.UpdateProfileAsync(CurrentUserId, request, ct), "Profile updated.");

    [HttpGet("addresses")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AddressDto>>>> GetAddresses(CancellationToken ct)
        => OkResponse(await shoppingService.GetAddressesAsync(CurrentUserId, ct));

    [HttpPost("addresses")]
    public async Task<ActionResult<ApiResponse<AddressDto>>> CreateAddress([FromBody] UpsertAddressRequest request, CancellationToken ct)
    {
        await addressValidator.ValidateAndThrowAsync(request, ct);
        return CreatedResponse(await shoppingService.CreateAddressAsync(CurrentUserId, request, ct), "Address added.");
    }

    [HttpPut("addresses/{id:guid}")]
    public async Task<ActionResult<ApiResponse<AddressDto>>> UpdateAddress(Guid id, [FromBody] UpsertAddressRequest request, CancellationToken ct)
    {
        await addressValidator.ValidateAndThrowAsync(request, ct);
        return OkResponse(await shoppingService.UpdateAddressAsync(CurrentUserId, id, request, ct), "Address updated.");
    }

    [HttpDelete("addresses/{id:guid}")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteAddress(Guid id, CancellationToken ct)
    {
        await shoppingService.DeleteAddressAsync(CurrentUserId, id, ct);
        return OkResponse("Address deleted.");
    }
}
