using FluentValidation;
using ShopSphere.Domain.Enums;

namespace ShopSphere.Application.Features.Shopping;

public sealed record CartItemDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    string ProductSlug,
    string Sku,
    Guid? ProductVariantId,
    string? VariantName,
    string? ImageUrl,
    int Quantity,
    decimal UnitPrice,
    decimal LineSubTotal,
    decimal TaxRatePercent,
    int AvailableStock);

public sealed record CartDto(
    Guid Id,
    IReadOnlyList<CartItemDto> Items,
    int TotalQuantity,
    decimal SubTotal,
    decimal EstimatedTax,
    decimal EstimatedShipping,
    decimal EstimatedTotal);

public sealed record AddCartItemRequest(Guid ProductId, Guid? ProductVariantId, int Quantity = 1);
public sealed record UpdateCartItemRequest(int Quantity);

public sealed record WishlistItemDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    string ProductSlug,
    Guid? ProductVariantId,
    string? VariantName,
    string? ImageUrl,
    decimal Price,
    decimal? CompareAtPrice,
    bool InStock,
    DateTimeOffset AddedAt);

public sealed record WishlistDto(Guid Id, IReadOnlyList<WishlistItemDto> Items);
public sealed record AddWishlistItemRequest(Guid ProductId, Guid? ProductVariantId);

public sealed record CustomerProfileDto(
    Guid UserId,
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    DateOnly? DateOfBirth,
    Gender Gender,
    string? AvatarUrl,
    string? PreferredLanguage,
    string? PreferredCurrency,
    bool MarketingOptIn,
    int LoyaltyPoints);

public sealed record UpdateProfileRequest(
    string FirstName,
    string LastName,
    string? PhoneNumber,
    DateOnly? DateOfBirth,
    Gender Gender,
    string? PreferredLanguage,
    string? PreferredCurrency,
    bool MarketingOptIn);

public sealed record AddressDto(
    Guid Id,
    string Label,
    string FullName,
    string PhoneNumber,
    string AddressLine1,
    string? AddressLine2,
    string? Landmark,
    string City,
    string State,
    string PostalCode,
    string Country,
    AddressType AddressType,
    bool IsDefaultShipping,
    bool IsDefaultBilling);

public sealed record UpsertAddressRequest(
    string Label,
    string FullName,
    string PhoneNumber,
    string AddressLine1,
    string? AddressLine2,
    string? Landmark,
    string City,
    string State,
    string PostalCode,
    string Country,
    AddressType AddressType,
    bool IsDefaultShipping,
    bool IsDefaultBilling);

public sealed class AddCartItemValidator : AbstractValidator<AddCartItemRequest>
{
    public AddCartItemValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).InclusiveBetween(1, 50);
    }
}

public sealed class UpsertAddressValidator : AbstractValidator<UpsertAddressRequest>
{
    public UpsertAddressValidator()
    {
        RuleFor(x => x.Label).NotEmpty().MaximumLength(50);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(30);
        RuleFor(x => x.AddressLine1).NotEmpty().MaximumLength(250);
        RuleFor(x => x.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.State).NotEmpty().MaximumLength(100);
        RuleFor(x => x.PostalCode).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Country).NotEmpty().MaximumLength(100);
    }
}

public interface IShoppingService
{
    Task<CartDto> GetCartAsync(Guid userId, CancellationToken ct = default);
    Task<CartDto> AddCartItemAsync(Guid userId, AddCartItemRequest request, CancellationToken ct = default);
    Task<CartDto> UpdateCartItemAsync(Guid userId, Guid itemId, UpdateCartItemRequest request, CancellationToken ct = default);
    Task<CartDto> RemoveCartItemAsync(Guid userId, Guid itemId, CancellationToken ct = default);
    Task ClearCartAsync(Guid userId, CancellationToken ct = default);

    Task<WishlistDto> GetWishlistAsync(Guid userId, CancellationToken ct = default);
    Task<WishlistDto> AddWishlistItemAsync(Guid userId, AddWishlistItemRequest request, CancellationToken ct = default);
    Task<WishlistDto> RemoveWishlistItemAsync(Guid userId, Guid itemId, CancellationToken ct = default);

    Task<CustomerProfileDto> GetProfileAsync(Guid userId, CancellationToken ct = default);
    Task<CustomerProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<AddressDto>> GetAddressesAsync(Guid userId, CancellationToken ct = default);
    Task<AddressDto> CreateAddressAsync(Guid userId, UpsertAddressRequest request, CancellationToken ct = default);
    Task<AddressDto> UpdateAddressAsync(Guid userId, Guid addressId, UpsertAddressRequest request, CancellationToken ct = default);
    Task DeleteAddressAsync(Guid userId, Guid addressId, CancellationToken ct = default);
}

